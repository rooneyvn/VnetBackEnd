using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace VNET_MEDIA_SERVER.Dataflows;

public class EndpointRequestStats
{
	private long _total;

	private long _success;

	private long _failed;

	private long _error;

	private long _total_elapsed_ms;

	private long _max_elapsed_ms;

	private readonly ConcurrentDictionary<int, long> _status_counts = new ConcurrentDictionary<int, long>();

	public long total => Interlocked.Read(ref _total);

	public long success => Interlocked.Read(ref _success);

	public long failed => Interlocked.Read(ref _failed);

	public long error => Interlocked.Read(ref _error);

	public long max_elapsed_ms => Interlocked.Read(ref _max_elapsed_ms);

	public long avg_elapsed_ms
	{
		get
		{
			if (total != 0L)
			{
				return Interlocked.Read(ref _total_elapsed_ms) / total;
			}
			return 0L;
		}
	}

	public IReadOnlyDictionary<int, long> status_counts => _status_counts;

	public void Record(int statusCode, long elapsedMs)
	{
		Interlocked.Increment(ref _total);
		Interlocked.Increment(ref GetOutcomeCounter(statusCode));
		Interlocked.Add(ref _total_elapsed_ms, elapsedMs);
		UpdateMax(elapsedMs);
		_status_counts.AddOrUpdate(statusCode, 1L, (int _, long count) => count + 1);
	}

	private ref long GetOutcomeCounter(int statusCode)
	{
		if (statusCode >= 500)
		{
			return ref _error;
		}
		if (statusCode >= 400)
		{
			return ref _failed;
		}
		return ref _success;
	}

	private void UpdateMax(long elapsedMs)
	{
		long current = Interlocked.Read(ref _max_elapsed_ms);
		while (elapsedMs > current)
		{
			long observed = Interlocked.CompareExchange(ref _max_elapsed_ms, elapsedMs, current);
			if (observed == current)
			{
				break;
			}
			current = observed;
		}
	}
}
