using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using VNET_AT_Backend.Processors.Aithings;

namespace VNET_AT_Backend.Main;

public static class AithingsHistoryPool
{
	private static readonly ConcurrentDictionary<string, List<AithingsPackage>> _pendingPackets = new ConcurrentDictionary<string, List<AithingsPackage>>();

	private static readonly ConcurrentDictionary<string, DateTime> _lastReceived = new ConcurrentDictionary<string, DateTime>();

	private static readonly ConcurrentDictionary<string, object> _locks = new ConcurrentDictionary<string, object>();

	private static readonly ConcurrentDictionary<string, bool> _processing = new ConcurrentDictionary<string, bool>();

	public static void Add(string imei, AithingsPackage pkg)
	{
		object deviceLock = _locks.GetOrAdd(imei, (string _) => new object());
		lock (deviceLock)
		{
			if (!_pendingPackets.ContainsKey(imei))
			{
				_pendingPackets[imei] = new List<AithingsPackage>();
			}
			List<AithingsPackage> list = _pendingPackets[imei];
			list.Add(pkg);
			int cap = Constants.HISTORY_MAX_PACKETS * 4;
			if (list.Count > cap)
			{
				int removeCount = list.Count - cap;
				list.RemoveRange(0, removeCount);
			}
			_lastReceived[imei] = DateTime.UtcNow.AddHours(7.0);
			_processing.TryAdd(imei, value: false);
		}
	}

	public static List<string> GetImeisReadyToProcess()
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		List<string> ready = new List<string>();
		foreach (string imei in _pendingPackets.Keys)
		{
			if (!(_processing.TryGetValue(imei, out var isProcessing) && isProcessing) && _pendingPackets.TryGetValue(imei, out List<AithingsPackage> packets) && packets.Count != 0 && _lastReceived.TryGetValue(imei, out var lastTime))
			{
				double idleSeconds = (gmt7Now - lastTime).TotalSeconds;
				if (idleSeconds >= (double)Constants.HISTORY_IDLE_SECONDS || packets.Count >= Constants.HISTORY_MAX_PACKETS)
				{
					ready.Add(imei);
				}
			}
		}
		return ready;
	}

	public static List<AithingsPackage> TakePackets(string imei)
	{
		object deviceLock = _locks.GetOrAdd(imei, (string _) => new object());
		lock (deviceLock)
		{
			if (!_pendingPackets.TryGetValue(imei, out List<AithingsPackage> packets) || packets.Count == 0)
			{
				return new List<AithingsPackage>();
			}
			List<AithingsPackage> taken = packets;
			_pendingPackets[imei] = new List<AithingsPackage>();
			return taken;
		}
	}

	public static void SetProcessing(string imei, bool value)
	{
		_processing[imei] = value;
	}

	public static int GetPendingDeviceCount()
	{
		return _pendingPackets.Count<KeyValuePair<string, List<AithingsPackage>>>((KeyValuePair<string, List<AithingsPackage>> kv) => kv.Value.Count > 0);
	}

	public static void CleanupIdleEntries()
	{
		DateTime value = DateTime.UtcNow;
		DateTime gmt7Now = value.AddHours(7.0);
		foreach (string imei in _pendingPackets.Keys)
		{
			object deviceLock = _locks.GetOrAdd(imei, (string _) => new object());
			lock (deviceLock)
			{
				if (!(_processing.TryGetValue(imei, out var isProcessing) && isProcessing) && (!_pendingPackets.TryGetValue(imei, out List<AithingsPackage> list) || list.Count <= 0) && (!_lastReceived.TryGetValue(imei, out var lastTime) || !((gmt7Now - lastTime).TotalSeconds < (double)(Constants.HISTORY_IDLE_SECONDS * 2))))
				{
					_pendingPackets.TryRemove(imei, out List<AithingsPackage> _);
					_lastReceived.TryRemove(imei, out value);
					_processing.TryRemove(imei, out var _);
					_locks.TryRemove(imei, out object _);
				}
			}
		}
	}
}
