using System;
using System.Collections.Generic;
using VNET_AT_Backend.Models.Monitoring;

namespace VNET_AT_Backend.Main;

internal sealed class TcpApplicationSnapshotBuilder
{
	private const int TOP_REMOTE_PREFIX_COUNT = 10;

	private readonly long _nowMs;

	private readonly TcpGroupAccumulator _all = new TcpGroupAccumulator();

	private readonly Dictionary<string, TcpGroupAccumulator> _processors = new Dictionary<string, TcpGroupAccumulator>();

	private readonly Dictionary<string, long> _remoteIpCounts = new Dictionary<string, long>();

	private readonly Dictionary<string, TcpRemotePrefixAccumulator> _remotePrefixes = new Dictionary<string, TcpRemotePrefixAccumulator>();

	private readonly TcpConnectionAgeBuckets _ageBuckets = new TcpConnectionAgeBuckets();

	private readonly TcpConnectionIdleBuckets _idleBuckets = new TcpConnectionIdleBuckets();

	internal TcpApplicationSnapshotBuilder(long nowMs)
	{
		_nowMs = nowMs;
		string[] pROCESSORS = TcpConnectionStats.PROCESSORS;
		foreach (string processor in pROCESSORS)
		{
			_processors[processor] = new TcpGroupAccumulator();
		}
	}

	internal void Add(TcpConnectionEntry entry)
	{
		TcpConnectionFacts facts = TcpConnectionFacts.From(entry, _nowMs);
		_all.Add(facts);
		GetProcessorAccumulator(facts.processor).Add(facts);
		AddRemoteIp(facts.remote_ip);
		AddRemotePrefix(facts);
		AddAgeBucket(facts.age_seconds);
		AddIdleBucket(facts.idle_seconds);
	}

	internal TcpApplicationStatus Build(long peak, long opened, long closed, long receivedBytes, long receiveCallbacks)
	{
		TcpApplicationStatus status = new TcpApplicationStatus
		{
			snapshot_at_utc = _nowMs / 1000,
			peak_connections_since_start = peak,
			opened_total_since_start = opened,
			closed_total_since_start = closed,
			received_bytes_total_since_start = receivedBytes,
			receive_callbacks_total_since_start = receiveCallbacks,
			unique_remote_ips = _remoteIpCounts.Count,
			max_connections_per_remote_ip = GetMaxConnectionsPerIp(),
			rates_last_minute = TcpConnectionStats.BuildRateStatus(_nowMs / 1000),
			idle_cleanup = TcpIdleConnectionReaper.GetStatus(),
			age_buckets = _ageBuckets,
			idle_buckets = _idleBuckets,
			by_processor = BuildProcessorStatus(),
			top_remote_prefixes = BuildTopRemotePrefixes()
		};
		_all.ApplyTo(status);
		ApplyRatios(status);
		return status;
	}

	private TcpGroupAccumulator GetProcessorAccumulator(string processor)
	{
		if (_processors.TryGetValue(processor, out TcpGroupAccumulator accumulator))
		{
			return accumulator;
		}
		accumulator = new TcpGroupAccumulator();
		_processors[processor] = accumulator;
		return accumulator;
	}

	private void AddRemoteIp(string remoteIp)
	{
		_remoteIpCounts.TryGetValue(remoteIp, out var count);
		_remoteIpCounts[remoteIp] = count + 1;
	}

	private void AddRemotePrefix(TcpConnectionFacts facts)
	{
		if (!_remotePrefixes.TryGetValue(facts.remote_prefix, out TcpRemotePrefixAccumulator prefix))
		{
			prefix = new TcpRemotePrefixAccumulator(facts.remote_prefix);
			_remotePrefixes[facts.remote_prefix] = prefix;
		}
		prefix.Add(facts);
	}

	private Dictionary<string, TcpConnectionGroupStatus> BuildProcessorStatus()
	{
		Dictionary<string, TcpConnectionGroupStatus> result = new Dictionary<string, TcpConnectionGroupStatus>();
		foreach (KeyValuePair<string, TcpGroupAccumulator> item in _processors)
		{
			result[item.Key] = item.Value.Build();
		}
		return result;
	}

	private List<TcpRemotePrefixStatus> BuildTopRemotePrefixes()
	{
		PriorityQueue<TcpRemotePrefixAccumulator, long> queue = new PriorityQueue<TcpRemotePrefixAccumulator, long>();
		foreach (TcpRemotePrefixAccumulator prefix2 in _remotePrefixes.Values)
		{
			queue.Enqueue(prefix2, prefix2.current_connections);
			if (queue.Count > 10)
			{
				queue.Dequeue();
			}
		}
		List<TcpRemotePrefixStatus> result = new List<TcpRemotePrefixStatus>();
		TcpRemotePrefixAccumulator prefix;
		long priority;
		while (queue.TryDequeue(out prefix, out priority))
		{
			result.Add(prefix.Build());
		}
		result.Reverse();
		return result;
	}

	private long GetMaxConnectionsPerIp()
	{
		long max = 0L;
		foreach (long count in _remoteIpCounts.Values)
		{
			max = Math.Max(max, count);
		}
		return max;
	}

	private void ApplyRatios(TcpApplicationStatus status)
	{
		if (status.current_connections != 0L)
		{
			status.inactive_percent = Percent(status.inactive_connections, status.current_connections);
			status.no_data_percent = Percent(status.no_data_connections, status.current_connections);
			long unknown = status.unknown_device_connections + status.unidentified_connections;
			status.unknown_or_unidentified_percent = Percent(unknown, status.current_connections);
			if (status.unique_known_devices > 0)
			{
				status.connections_per_unique_known_device = Math.Round((double)status.current_connections / (double)status.unique_known_devices, 2);
			}
		}
	}

	private static double Percent(long value, long total)
	{
		if (total != 0L)
		{
			return Math.Round((double)value / (double)total * 100.0, 2);
		}
		return 0.0;
	}

	private void AddAgeBucket(long seconds)
	{
		if (seconds < 10)
		{
			_ageBuckets.under_10_seconds++;
		}
		else if (seconds < 60)
		{
			_ageBuckets.from_10_to_60_seconds++;
		}
		else if (seconds < 300)
		{
			_ageBuckets.from_1_to_5_minutes++;
		}
		else if (seconds < 1800)
		{
			_ageBuckets.from_5_to_30_minutes++;
		}
		else
		{
			_ageBuckets.over_30_minutes++;
		}
	}

	private void AddIdleBucket(long seconds)
	{
		if (seconds < 60)
		{
			_idleBuckets.under_1_minute++;
		}
		else if (seconds < 300)
		{
			_idleBuckets.from_1_to_5_minutes++;
		}
		else if (seconds < 1800)
		{
			_idleBuckets.from_5_to_30_minutes++;
		}
		else
		{
			_idleBuckets.over_30_minutes++;
		}
	}
}
