using System;
using System.Collections.Generic;
using VNET_AT_Backend.Models.Monitoring;

namespace VNET_AT_Backend.Main;

internal sealed class TcpGroupAccumulator
{
	private readonly HashSet<string> _knownDeviceImeis = new HashSet<string>(StringComparer.Ordinal);

	private long _current;

	private long _active;

	private long _inactive;

	private long _noData;

	private long _known;

	private long _unknown;

	private long _unidentified;

	private long _receivedBytes;

	private long _lastActivityUtc;

	private long _maxIdleSeconds;

	internal void Add(TcpConnectionFacts facts)
	{
		_current++;
		if (facts.is_active)
		{
			_active++;
		}
		else
		{
			_inactive++;
		}
		if (facts.has_no_data)
		{
			_noData++;
		}
		AddIdentity(facts);
		_receivedBytes += facts.received_bytes;
		_lastActivityUtc = Math.Max(_lastActivityUtc, facts.last_activity_at_utc);
		_maxIdleSeconds = Math.Max(_maxIdleSeconds, facts.idle_seconds);
	}

	internal TcpConnectionGroupStatus Build()
	{
		TcpConnectionGroupStatus status = new TcpConnectionGroupStatus();
		ApplyTo(status);
		return status;
	}

	internal void ApplyTo(TcpConnectionGroupStatus status)
	{
		status.current_connections = _current;
		status.active_connections = _active;
		status.inactive_connections = _inactive;
		status.no_data_connections = _noData;
		status.known_device_connections = _known;
		status.unknown_device_connections = _unknown;
		status.unidentified_connections = _unidentified;
		status.identified_connections = _known + _unknown;
		status.unique_known_devices = _knownDeviceImeis.Count;
		status.duplicate_device_connections = _known - _knownDeviceImeis.Count;
		status.received_bytes_current_connections = _receivedBytes;
		status.last_activity_at_utc = _lastActivityUtc;
		status.max_idle_seconds = _maxIdleSeconds;
	}

	private void AddIdentity(TcpConnectionFacts facts)
	{
		if (string.IsNullOrEmpty(facts.imei))
		{
			_unidentified++;
			return;
		}
		if (!facts.is_known_device)
		{
			_unknown++;
			return;
		}
		_known++;
		_knownDeviceImeis.Add(facts.imei);
	}
}
