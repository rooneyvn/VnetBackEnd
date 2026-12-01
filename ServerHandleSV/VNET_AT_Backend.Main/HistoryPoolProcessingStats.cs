using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace VNET_AT_Backend.Main;

public static class HistoryPoolProcessingStats
{
	private class PoolBucket
	{
		public readonly object Lock = new object();

		public readonly long[] BucketSecond = new long[60];

		public readonly int[] BucketCount = new int[60];
	}

	private const int RING_SIZE = 60;

	private static readonly ConcurrentDictionary<string, PoolBucket> _stats = new ConcurrentDictionary<string, PoolBucket>();

	public static void Record(string pool, int packetCount)
	{
		if (packetCount <= 0)
		{
			return;
		}
		PoolBucket bucket = _stats.GetOrAdd(pool, (string _) => new PoolBucket());
		long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		lock (bucket.Lock)
		{
			int idx = (int)(nowSec % 60);
			if (bucket.BucketSecond[idx] != nowSec)
			{
				bucket.BucketSecond[idx] = nowSec;
				bucket.BucketCount[idx] = 0;
			}
			bucket.BucketCount[idx] += packetCount;
		}
	}

	public static Dictionary<string, double> GetAvgPerSecondInLastMinute()
	{
		Dictionary<string, double> result = new Dictionary<string, double>();
		long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		foreach (KeyValuePair<string, PoolBucket> kv in _stats)
		{
			PoolBucket bucket = kv.Value;
			long sum = 0L;
			lock (bucket.Lock)
			{
				for (int i = 0; i < 60; i++)
				{
					if (nowSec - bucket.BucketSecond[i] < 60)
					{
						sum += bucket.BucketCount[i];
					}
				}
			}
			if (sum > 0)
			{
				result[kv.Key] = (double)sum / 60.0;
			}
		}
		return result;
	}
}
