using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading;
using VNET_AT_Backend.Models.Monitoring;

namespace VNET_AT_Backend.Main;

public static class TcpOsSocketStats
{
	public const int SAMPLE_INTERVAL_SECONDS = 30;

	private static TcpOperatingSystemStatus _snapshot = CreateEmptyStatus();

	public static void RefreshSnapshot()
	{
		Stopwatch watch = Stopwatch.StartNew();
		try
		{
			TcpOperatingSystemStatus status = CreateEmptyStatus();
			Dictionary<int, string> ports = BuildPortMap();
			TcpConnectionInformation[] activeTcpConnections = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections();
			foreach (TcpConnectionInformation connection in activeTcpConnections)
			{
				if (ports.TryGetValue(connection.LocalEndPoint.Port, out var listener))
				{
					AddState(status.by_listener[listener], connection.State);
					AddState(status.all_listeners, connection.State);
				}
			}
			watch.Stop();
			status.sampled_at_utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			status.sample_duration_ms = watch.ElapsedMilliseconds;
			Volatile.Write(ref _snapshot, status);
		}
		catch (Exception ex)
		{
			watch.Stop();
			RecordSampleError(ex, watch.ElapsedMilliseconds);
		}
	}

	public static TcpOperatingSystemStatus GetStatus()
	{
		TcpOperatingSystemStatus snapshot = Volatile.Read(ref _snapshot);
		TcpOperatingSystemStatus result = CloneStatus(snapshot);
		if (result.sampled_at_utc > 0)
		{
			long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
			result.sample_age_seconds = Math.Max(0L, now - result.sampled_at_utc);
		}
		return result;
	}

	private static Dictionary<int, string> BuildPortMap()
	{
		Dictionary<int, string> ports = new Dictionary<int, string>();
		ports[Program.TCP_TG102_PORT] = "TG102_TCP";
		ports[Program.TCP_EV04_PORT] = "EV04_TCP";
		ports[Program.TCP_PROTRACK_PORT] = "PROTRACK_TCP";
		ports[Program.TCP_C05_PORT] = "C05_BRACELET";
		ports[Program.TCP_COMMON_PORT] = "COMMON";
		return ports;
	}

	private static TcpOperatingSystemStatus CreateEmptyStatus()
	{
		return new TcpOperatingSystemStatus
		{
			by_listener = new Dictionary<string, TcpStateStatus>
			{
				["TG102_TCP"] = new TcpStateStatus(),
				["EV04_TCP"] = new TcpStateStatus(),
				["PROTRACK_TCP"] = new TcpStateStatus(),
				["C05_BRACELET"] = new TcpStateStatus(),
				["COMMON"] = new TcpStateStatus()
			}
		};
	}

	private static void AddState(TcpStateStatus status, TcpState state)
	{
		status.total++;
		switch (state)
		{
		case TcpState.Established:
			status.established++;
			break;
		case TcpState.SynReceived:
			status.syn_received++;
			break;
		case TcpState.TimeWait:
			status.time_wait++;
			break;
		case TcpState.CloseWait:
			status.close_wait++;
			break;
		case TcpState.FinWait1:
			status.fin_wait_1++;
			break;
		case TcpState.FinWait2:
			status.fin_wait_2++;
			break;
		case TcpState.LastAck:
			status.last_ack++;
			break;
		case TcpState.Closing:
			status.closing++;
			break;
		default:
			status.other++;
			break;
		}
	}

	private static void RecordSampleError(Exception exception, long durationMs)
	{
		TcpOperatingSystemStatus previous = Volatile.Read(ref _snapshot);
		TcpOperatingSystemStatus failed = CloneStatus(previous);
		failed.sample_duration_ms = durationMs;
		failed.sample_error = "OS TCP state sampling failed. Check server logs.";
		Volatile.Write(ref _snapshot, failed);
		Logger.exLog(null, $"TcpOsSocketStats.RefreshSnapshot failed: {exception}");
	}

	private static TcpOperatingSystemStatus CloneStatus(TcpOperatingSystemStatus source)
	{
		TcpOperatingSystemStatus result = new TcpOperatingSystemStatus
		{
			sampled_at_utc = source.sampled_at_utc,
			sample_age_seconds = source.sample_age_seconds,
			sample_duration_ms = source.sample_duration_ms,
			sample_error = source.sample_error,
			all_listeners = CloneState(source.all_listeners)
		};
		foreach (KeyValuePair<string, TcpStateStatus> item in source.by_listener)
		{
			result.by_listener[item.Key] = CloneState(item.Value);
		}
		return result;
	}

	private static TcpStateStatus CloneState(TcpStateStatus source)
	{
		return new TcpStateStatus
		{
			total = source.total,
			established = source.established,
			syn_received = source.syn_received,
			time_wait = source.time_wait,
			close_wait = source.close_wait,
			fin_wait_1 = source.fin_wait_1,
			fin_wait_2 = source.fin_wait_2,
			last_ack = source.last_ack,
			closing = source.closing,
			other = source.other
		};
	}
}
