using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using VNET_AT_Backend.Connectors;

namespace VNET_AT_Backend.Main;

public static class TrackingvnHistoryPool
{
	private static readonly ConcurrentDictionary<long, List<TrackingvnPackage>> _pendingPackets = new ConcurrentDictionary<long, List<TrackingvnPackage>>();

	private static readonly ConcurrentDictionary<long, DateTime> _lastReceived = new ConcurrentDictionary<long, DateTime>();

	private static readonly ConcurrentDictionary<long, object> _locks = new ConcurrentDictionary<long, object>();

	private static readonly ConcurrentDictionary<long, bool> _processing = new ConcurrentDictionary<long, bool>();

	public static void Add(long device_id, TrackingvnPackage pkg)
	{
		object deviceLock = _locks.GetOrAdd(device_id, (long _) => new object());
		lock (deviceLock)
		{
			if (!_pendingPackets.ContainsKey(device_id))
			{
				_pendingPackets[device_id] = new List<TrackingvnPackage>();
			}
			List<TrackingvnPackage> list = _pendingPackets[device_id];
			list.Add(pkg);
			int cap = Constants.HISTORY_MAX_PACKETS * 4;
			if (list.Count > cap)
			{
				int removeCount = list.Count - cap;
				list.RemoveRange(0, removeCount);
			}
			_lastReceived[device_id] = DateTime.UtcNow.AddHours(7.0);
			_processing.TryAdd(device_id, value: false);
		}
	}

	public static List<long> GetDeviceIdsReadyToProcess()
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		List<long> ready = new List<long>();
		foreach (long device_id in _pendingPackets.Keys)
		{
			if (!(_processing.TryGetValue(device_id, out var isProcessing) && isProcessing) && _pendingPackets.TryGetValue(device_id, out List<TrackingvnPackage> packets) && packets.Count != 0 && _lastReceived.TryGetValue(device_id, out var lastTime))
			{
				double idleSeconds = (gmt7Now - lastTime).TotalSeconds;
				if (idleSeconds >= (double)Constants.HISTORY_IDLE_SECONDS || packets.Count >= Constants.HISTORY_MAX_PACKETS)
				{
					ready.Add(device_id);
				}
			}
		}
		return ready;
	}

	public static List<TrackingvnPackage> TakePackets(long device_id)
	{
		object deviceLock = _locks.GetOrAdd(device_id, (long _) => new object());
		lock (deviceLock)
		{
			if (!_pendingPackets.TryGetValue(device_id, out List<TrackingvnPackage> packets) || packets.Count == 0)
			{
				return new List<TrackingvnPackage>();
			}
			List<TrackingvnPackage> taken = packets;
			_pendingPackets[device_id] = new List<TrackingvnPackage>();
			return taken;
		}
	}

	public static void SetProcessing(long device_id, bool value)
	{
		_processing[device_id] = value;
	}

	public static int GetPendingDeviceCount()
	{
		return _pendingPackets.Count<KeyValuePair<long, List<TrackingvnPackage>>>((KeyValuePair<long, List<TrackingvnPackage>> kv) => kv.Value.Count > 0);
	}

	public static void CleanupIdleEntries()
	{
		DateTime value = DateTime.UtcNow;
		DateTime gmt7Now = value.AddHours(7.0);
		foreach (long device_id in _pendingPackets.Keys)
		{
			object deviceLock = _locks.GetOrAdd(device_id, (long _) => new object());
			lock (deviceLock)
			{
				if (!(_processing.TryGetValue(device_id, out var isProcessing) && isProcessing) && (!_pendingPackets.TryGetValue(device_id, out List<TrackingvnPackage> list) || list.Count <= 0) && (!_lastReceived.TryGetValue(device_id, out var lastTime) || !((gmt7Now - lastTime).TotalSeconds < (double)(Constants.HISTORY_IDLE_SECONDS * 2))))
				{
					_pendingPackets.TryRemove(device_id, out List<TrackingvnPackage> _);
					_lastReceived.TryRemove(device_id, out value);
					_processing.TryRemove(device_id, out var _);
					_locks.TryRemove(device_id, out object _);
				}
			}
		}
	}
}
