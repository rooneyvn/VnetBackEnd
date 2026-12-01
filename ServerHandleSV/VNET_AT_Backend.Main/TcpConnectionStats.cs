using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.Monitoring;

namespace VNET_AT_Backend.Main;

public static class TcpConnectionStats
{
	public const int ACTIVE_WINDOW_SECONDS = 300;

	public const int SHORT_LIVED_SECONDS = 10;

	public const int APPLICATION_SAMPLE_INTERVAL_SECONDS = 10;

	public const string UNDETECTED_COMMON = "UNDETECTED_COMMON";

	internal static readonly string[] PROCESSORS = new string[7] { "TG102_TCP", "TG102_TCP_COMMON", "EV04_TCP", "EV04_TCP_COMMON", "PROTRACK_TCP", "C05_BRACELET", "UNDETECTED_COMMON" };

	private static readonly ConcurrentDictionary<DeviceClient, TcpConnectionEntry> CONNECTIONS = new ConcurrentDictionary<DeviceClient, TcpConnectionEntry>();

	private static TcpApplicationStatus _applicationSnapshot = CreateEmptyApplicationStatus();

	private static long _openedTotal;

	private static long _closedTotal;

	private static long _receivedBytesTotal;

	private static long _receiveCallbacksTotal;

	private static long _currentConnections;

	private static long _peakConnections;

	private const int RATE_RING_SIZE = 60;

	private static readonly object RATE_LOCK = new object();

	private static readonly TcpRateBucket[] RATE_BUCKETS = CreateRateBuckets();

	public static void Register(DeviceClient client, string processor, Action<DeviceClient, string>? disconnect = null)
	{
		long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		TcpConnectionEntry entry = new TcpConnectionEntry(client.remoteIp, processor, nowMs, disconnect);
		if (CONNECTIONS.TryAdd(client, entry))
		{
			Interlocked.Increment(ref _openedTotal);
			long current = Interlocked.Increment(ref _currentConnections);
			UpdatePeak(current);
			RecordRate(1L, 0L, 0L, 0L, 0L, 0L, 0L);
		}
	}

	public static void RecordReceived(DeviceClient client, int byteCount)
	{
		if (byteCount > 0 && CONNECTIONS.TryGetValue(client, out TcpConnectionEntry entry))
		{
			entry.RecordReceived(byteCount, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
			Interlocked.Add(ref _receivedBytesTotal, byteCount);
			Interlocked.Increment(ref _receiveCallbacksTotal);
			RecordRate(0L, 0L, byteCount, 1L, 0L, 0L, 0L);
		}
	}

	public static void SetProcessor(DeviceClient client, string processor)
	{
		if (CONNECTIONS.TryGetValue(client, out TcpConnectionEntry entry))
		{
			entry.SetProcessor(processor);
		}
	}

	public static void SetDeviceImei(DeviceClient client, string imei)
	{
		if (CONNECTIONS.TryGetValue(client, out TcpConnectionEntry entry))
		{
			bool isKnownDevice = !string.IsNullOrWhiteSpace(imei) && DataPool.deviceImeiMaps.ContainsKey(imei);
			entry.SetDeviceImei(imei, isKnownDevice);
		}
	}

	public static void Unregister(DeviceClient client, string reason)
	{
		if (CONNECTIONS.TryRemove(client, out TcpConnectionEntry entry))
		{
			long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			bool noData = entry.GetReceivedBytes() == 0;
			bool shortLived = nowMs - entry.connected_at_utc_ms <= 10000;
			Interlocked.Increment(ref _closedTotal);
			Interlocked.Decrement(ref _currentConnections);
			RecordRate(0L, 1L, 0L, 0L, shortLived ? 1 : 0, noData ? 1 : 0, IsInvalidProtocol(reason) ? 1 : 0, reason);
		}
	}

	public static TcpConnectionStatus GetStatus()
	{
		return new TcpConnectionStatus
		{
			thresholds = BuildThresholds(),
			application = Volatile.Read(ref _applicationSnapshot),
			operating_system = TcpOsSocketStats.GetStatus(),
			listeners = BuildListenerStatus()
		};
	}

	private static TcpConnectionThresholds BuildThresholds()
	{
		return new TcpConnectionThresholds
		{
			active_window_seconds = 300,
			short_lived_seconds = 10,
			idle_timeout_seconds = TcpIdleConnectionReaper.GetIdleTimeoutSeconds(),
			application_sample_interval_seconds = 10,
			os_sample_interval_seconds = 30
		};
	}

	private static Dictionary<string, TcpListenerStatus> BuildListenerStatus()
	{
		return new Dictionary<string, TcpListenerStatus>
		{
			["TG102_TCP"] = BuildListener(Program.TCP_TG102_PORT, Program.handler?.m_mainSocket, Program.handler != null && !Program.handler.stopping),
			["EV04_TCP"] = BuildListener(Program.TCP_EV04_PORT, Program.ev04_handler?.m_mainSocket, Program.ev04_handler != null && !Program.ev04_handler.stopping),
			["PROTRACK_TCP"] = BuildListener(Program.TCP_PROTRACK_PORT, Program.protrack_handler?.m_mainSocket, Program.protrack_handler != null && !Program.protrack_handler.stopping),
			["COMMON"] = BuildListener(Program.TCP_COMMON_PORT, Program.common_handler?.m_mainSocket, Program.common_handler != null && !Program.common_handler.stopping)
		};
	}

	private static TcpListenerStatus BuildListener(int port, Socket? socket, bool handlerRunning)
	{
		bool listening = false;
		try
		{
			listening = handlerRunning && (socket?.IsBound ?? false);
		}
		catch (ObjectDisposedException)
		{
		}
		return new TcpListenerStatus
		{
			port = port,
			listening = listening
		};
	}

	private static void UpdatePeak(long current)
	{
		long peak = Volatile.Read(ref _peakConnections);
		while (current > peak)
		{
			long previous = Interlocked.CompareExchange(ref _peakConnections, current, peak);
			if (previous == peak)
			{
				break;
			}
			peak = previous;
		}
	}

	private static bool IsInvalidProtocol(string reason)
	{
		return string.Equals(reason, "invalid_protocol", StringComparison.Ordinal);
	}

	public static TcpIdleScanResult GetIdleCandidates(long idleTimeoutSeconds, int maxCandidates)
	{
		TcpIdleScanResult result = new TcpIdleScanResult();
		long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		long idleTimeoutMs = idleTimeoutSeconds * 1000;
		foreach (KeyValuePair<DeviceClient, TcpConnectionEntry> item in CONNECTIONS)
		{
			result.scanned_count++;
			if (nowMs - item.Value.GetLastActivityUtcMs() > idleTimeoutMs)
			{
				result.idle_count++;
				Action<DeviceClient, string> disconnect = item.Value.disconnect;
				if (disconnect != null && result.candidates.Count < maxCandidates)
				{
					result.candidates.Add(new TcpIdleCandidate(item.Key, disconnect));
				}
			}
		}
		return result;
	}

	private static void RecordRate(long accepted = 0L, long disconnected = 0L, long receivedBytes = 0L, long receiveCallbacks = 0L, long shortLived = 0L, long closedBeforeData = 0L, long invalidProtocol = 0L, string disconnectReason = "")
	{
		long nowSecond = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		lock (RATE_LOCK)
		{
			TcpRateBucket bucket = RATE_BUCKETS[(int)(nowSecond % 60)];
			if (bucket.second != nowSecond)
			{
				bucket.Reset(nowSecond);
			}
			bucket.accepted += accepted;
			bucket.disconnected += disconnected;
			bucket.received_bytes += receivedBytes;
			bucket.receive_callbacks += receiveCallbacks;
			bucket.short_lived += shortLived;
			bucket.closed_before_data += closedBeforeData;
			bucket.invalid_protocol += invalidProtocol;
			AddDisconnectReason(bucket, disconnectReason);
		}
	}

	internal static TcpConnectionRateStatus BuildRateStatus(long nowSecond)
	{
		TcpRateTotals totals;
		lock (RATE_LOCK)
		{
			totals = AggregateRateWindow(nowSecond);
		}
		return new TcpConnectionRateStatus
		{
			accepted_per_sec = (double)totals.accepted / 60.0,
			accepted_peak_per_sec = totals.accepted_peak,
			disconnected_per_sec = (double)totals.disconnected / 60.0,
			disconnected_peak_per_sec = totals.disconnected_peak,
			received_bytes_per_sec = (double)totals.received_bytes / 60.0,
			receive_callbacks_per_sec = (double)totals.receive_callbacks / 60.0,
			short_lived_disconnected_per_sec = (double)totals.short_lived / 60.0,
			closed_before_first_data_per_sec = (double)totals.closed_before_data / 60.0,
			invalid_protocol_per_sec = (double)totals.invalid_protocol / 60.0,
			disconnect_reasons_last_minute = totals.disconnect_reasons
		};
	}

	private static TcpRateTotals AggregateRateWindow(long nowSecond)
	{
		TcpRateTotals totals = new TcpRateTotals();
		TcpRateBucket[] rATE_BUCKETS = RATE_BUCKETS;
		foreach (TcpRateBucket bucket in rATE_BUCKETS)
		{
			long age = nowSecond - bucket.second;
			if (age >= 0 && age < 60)
			{
				totals.Add(bucket);
			}
		}
		return totals;
	}

	private static void AddDisconnectReason(TcpRateBucket bucket, string reason)
	{
		if (!string.IsNullOrEmpty(reason))
		{
			switch (reason)
			{
			case "remote_closed":
				bucket.remote_closed++;
				break;
			case "socket_error":
				bucket.socket_error++;
				break;
			case "invalid_protocol":
				bucket.invalid_protocol_reason++;
				break;
			case "processing_error":
				bucket.processing_error++;
				break;
			case "server_shutdown":
				bucket.server_shutdown++;
				break;
			case "idle_timeout":
				bucket.idle_timeout++;
				break;
			default:
				bucket.other++;
				break;
			}
		}
	}

	private static TcpRateBucket[] CreateRateBuckets()
	{
		TcpRateBucket[] buckets = new TcpRateBucket[60];
		for (int i = 0; i < 60; i++)
		{
			buckets[i] = new TcpRateBucket();
		}
		return buckets;
	}

	public static void RefreshSnapshot()
	{
		Stopwatch watch = Stopwatch.StartNew();
		long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		TcpApplicationSnapshotBuilder builder = new TcpApplicationSnapshotBuilder(nowMs);
		foreach (TcpConnectionEntry entry in CONNECTIONS.Values)
		{
			builder.Add(entry);
		}
		TcpApplicationStatus snapshot = builder.Build(Interlocked.Read(ref _peakConnections), Interlocked.Read(ref _openedTotal), Interlocked.Read(ref _closedTotal), Interlocked.Read(ref _receivedBytesTotal), Interlocked.Read(ref _receiveCallbacksTotal));
		watch.Stop();
		snapshot.snapshot_duration_ms = watch.ElapsedMilliseconds;
		Volatile.Write(ref _applicationSnapshot, snapshot);
	}

	private static TcpApplicationStatus CreateEmptyApplicationStatus()
	{
		TcpApplicationStatus status = new TcpApplicationStatus();
		string[] pROCESSORS = PROCESSORS;
		foreach (string processor in pROCESSORS)
		{
			status.by_processor[processor] = new TcpConnectionGroupStatus();
		}
		return status;
	}
}
