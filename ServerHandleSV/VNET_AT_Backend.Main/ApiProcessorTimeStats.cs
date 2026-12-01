using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace VNET_AT_Backend.Main;

public static class ApiProcessorTimeStats
{
	private class ProcessorBucket
	{
		public readonly object Lock = new object();

		public readonly long[] BucketSecond = new long[60];

		public readonly long[] BucketElapsedMs = new long[60];

		public readonly int[] BucketPackageCount = new int[60];
	}

	private const int RING_SIZE = 60;

	private static readonly ConcurrentDictionary<string, ProcessorBucket> _stats = new ConcurrentDictionary<string, ProcessorBucket>();

	public static void Record(string processor, long elapsedMs, int packageCount)
	{
		if (packageCount <= 0)
		{
			return;
		}
		ProcessorBucket bucket = _stats.GetOrAdd(processor, (string _) => new ProcessorBucket());
		long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		lock (bucket.Lock)
		{
			int idx = (int)(nowSec % 60);
			if (bucket.BucketSecond[idx] != nowSec)
			{
				bucket.BucketSecond[idx] = nowSec;
				bucket.BucketElapsedMs[idx] = 0L;
				bucket.BucketPackageCount[idx] = 0;
			}
			bucket.BucketElapsedMs[idx] += elapsedMs;
			bucket.BucketPackageCount[idx] += packageCount;
		}
	}

	public static Dictionary<string, double> GetAvgMsPer1000InLastMinute()
	{
		Dictionary<string, double> result = new Dictionary<string, double>();
		long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		foreach (KeyValuePair<string, ProcessorBucket> kv in _stats)
		{
			ProcessorBucket bucket = kv.Value;
			long totalMs = 0L;
			int totalCount = 0;
			lock (bucket.Lock)
			{
				for (int i = 0; i < 60; i++)
				{
					if (nowSec - bucket.BucketSecond[i] < 60)
					{
						totalMs += bucket.BucketElapsedMs[i];
						totalCount += bucket.BucketPackageCount[i];
					}
				}
			}
			if (totalCount > 0)
			{
				result[kv.Key] = (double)totalMs / (double)totalCount * 1000.0;
			}
		}
		return result;
	}
}
