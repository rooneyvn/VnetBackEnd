using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace VNET_MEDIA_SERVER.Dataflows;

public class RequestStatsCollector
{
	private ConcurrentDictionary<string, EndpointRequestStats> _current = CreateTable();

	public void Record(string endpoint, int statusCode, long elapsedMs)
	{
		ConcurrentDictionary<string, EndpointRequestStats> table = Volatile.Read(ref _current);
		table.GetOrAdd(endpoint, (string _) => new EndpointRequestStats()).Record(statusCode, elapsedMs);
	}

	public IReadOnlyDictionary<string, EndpointRequestStats> TakeSnapshot()
	{
		return Interlocked.Exchange(ref _current, CreateTable());
	}

	private static ConcurrentDictionary<string, EndpointRequestStats> CreateTable()
	{
		return new ConcurrentDictionary<string, EndpointRequestStats>(StringComparer.Ordinal);
	}
}
