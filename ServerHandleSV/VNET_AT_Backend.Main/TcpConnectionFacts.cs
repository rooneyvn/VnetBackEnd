using System;

namespace VNET_AT_Backend.Main;

internal readonly struct TcpConnectionFacts
{
	internal readonly string processor;

	internal readonly string remote_ip;

	internal readonly string remote_prefix;

	internal readonly string imei;

	internal readonly bool is_known_device;

	internal readonly bool is_active;

	internal readonly bool has_no_data;

	internal readonly long age_seconds;

	internal readonly long idle_seconds;

	internal readonly long last_activity_at_utc;

	internal readonly long received_bytes;

	private TcpConnectionFacts(TcpConnectionEntry entry, long nowMs)
	{
		processor = entry.GetProcessor();
		remote_ip = entry.remote_ip;
		remote_prefix = entry.remote_prefix;
		imei = entry.GetDeviceImei();
		is_known_device = entry.IsKnownDevice();
		received_bytes = entry.GetReceivedBytes();
		has_no_data = received_bytes == 0;
		long lastActivityMs = entry.GetLastActivityUtcMs();
		age_seconds = ToElapsedSeconds(nowMs, entry.connected_at_utc_ms);
		idle_seconds = ToElapsedSeconds(nowMs, lastActivityMs);
		last_activity_at_utc = lastActivityMs / 1000;
		is_active = idle_seconds <= 300;
	}

	internal static TcpConnectionFacts From(TcpConnectionEntry entry, long nowMs)
	{
		return new TcpConnectionFacts(entry, nowMs);
	}

	private static long ToElapsedSeconds(long nowMs, long thenMs)
	{
		return Math.Max(0L, (nowMs - thenMs) / 1000);
	}
}
