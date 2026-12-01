using System;
using System.Net;
using System.Threading;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Main;

internal sealed class TcpConnectionEntry
{
	private string _processor;

	private string _deviceImei = string.Empty;

	private int _isKnownDevice;

	private long _lastActivityUtcMs;

	private long _receivedBytes;

	internal string remote_ip { get; } = string.Empty;


	internal string remote_prefix { get; } = string.Empty;


	internal long connected_at_utc_ms { get; }

	internal Action<DeviceClient, string>? disconnect { get; }

	internal TcpConnectionEntry(string remoteIp, string processor, long connectedAtUtcMs, Action<DeviceClient, string>? disconnect)
	{
		remote_ip = remoteIp ?? string.Empty;
		remote_prefix = BuildRemotePrefix(remote_ip);
		connected_at_utc_ms = connectedAtUtcMs;
		_lastActivityUtcMs = connectedAtUtcMs;
		_processor = processor;
		this.disconnect = disconnect;
	}

	internal void RecordReceived(int byteCount, long nowMs)
	{
		Interlocked.Add(ref _receivedBytes, byteCount);
		Interlocked.Exchange(ref _lastActivityUtcMs, nowMs);
	}

	internal void SetProcessor(string processor)
	{
		Volatile.Write(ref _processor, processor);
	}

	internal void SetDeviceImei(string imei, bool isKnownDevice)
	{
		Volatile.Write(ref _deviceImei, imei ?? string.Empty);
		Volatile.Write(ref _isKnownDevice, isKnownDevice ? 1 : 0);
	}

	internal string GetProcessor()
	{
		return Volatile.Read(ref _processor);
	}

	internal string GetDeviceImei()
	{
		return Volatile.Read(ref _deviceImei);
	}

	internal bool IsKnownDevice()
	{
		return Volatile.Read(ref _isKnownDevice) == 1;
	}

	internal long GetLastActivityUtcMs()
	{
		return Interlocked.Read(ref _lastActivityUtcMs);
	}

	internal long GetReceivedBytes()
	{
		return Interlocked.Read(ref _receivedBytes);
	}

	private static string BuildRemotePrefix(string remoteIp)
	{
		if (!IPAddress.TryParse(remoteIp, out IPAddress address))
		{
			return "UNKNOWN";
		}
		if (address.IsIPv4MappedToIPv6)
		{
			address = address.MapToIPv4();
		}
		byte[] bytes = address.GetAddressBytes();
		if (bytes.Length != 4)
		{
			string g1 = ((bytes[0] << 8) | bytes[1]).ToString("x");
			string g2 = ((bytes[2] << 8) | bytes[3]).ToString("x");
			string g3 = ((bytes[4] << 8) | bytes[5]).ToString("x");
			string g4 = ((bytes[6] << 8) | bytes[7]).ToString("x");
			return $"{g1}:{g2}:{g3}:{g4}::/64";
		}
		return $"{bytes[0]}.{bytes[1]}.{bytes[2]}.0/24";
	}
}
