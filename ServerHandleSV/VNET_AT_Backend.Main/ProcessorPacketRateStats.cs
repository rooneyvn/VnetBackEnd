using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace VNET_AT_Backend.Main;

public static class ProcessorPacketRateStats
{
	private class ProcessorBucket
	{
		public readonly object Lock = new object();

		public readonly long[] BucketSecond = new long[60];

		public readonly long[] BucketTotal = new long[60];

		public readonly long[] BucketUndefined = new long[60];

		public readonly long[] BucketError = new long[60];
	}

	private const int RING_SIZE = 60;

	private static readonly string[] PROCESSORS = new string[10] { "TCP", "AITHINGS", "KAFKA", "RABBIT", "EV04", "PROTRACK", "WETRACK", "C05", "SMBOX", "OTHER" };

	private static readonly ConcurrentDictionary<string, ProcessorBucket> _stats = new ConcurrentDictionary<string, ProcessorBucket>();

	public static void RecordSample(Dictionary<string, int> snapshot)
	{
		if (snapshot == null)
		{
			return;
		}
		long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		string[] pROCESSORS = PROCESSORS;
		foreach (string processor in pROCESSORS)
		{
			int t;
			long total = (snapshot.TryGetValue(processor, out t) ? t : 0);
			int u;
			long undefined = (snapshot.TryGetValue(processor + "_UNDEFINED", out u) ? u : 0);
			int e;
			long error = (snapshot.TryGetValue(processor + "_PARSE_ERROR", out e) ? e : 0);
			if (total <= 0 && undefined <= 0 && error <= 0)
			{
				continue;
			}
			ProcessorBucket bucket = _stats.GetOrAdd(processor, (string _) => new ProcessorBucket());
			lock (bucket.Lock)
			{
				int idx = (int)(nowSec % 60);
				if (bucket.BucketSecond[idx] != nowSec)
				{
					bucket.BucketSecond[idx] = nowSec;
					bucket.BucketTotal[idx] = 0L;
					bucket.BucketUndefined[idx] = 0L;
					bucket.BucketError[idx] = 0L;
				}
				bucket.BucketTotal[idx] += total;
				bucket.BucketUndefined[idx] += undefined;
				bucket.BucketError[idx] += error;
			}
		}
	}

	public static Dictionary<string, ProcessorPacketRateSnapshot> GetAvgPerSecondInLastMinute()
	{
		Dictionary<string, ProcessorPacketRateSnapshot> result = new Dictionary<string, ProcessorPacketRateSnapshot>();
		long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		foreach (KeyValuePair<string, ProcessorBucket> kv in _stats)
		{
			ProcessorBucket bucket = kv.Value;
			long totalSum = 0L;
			long undefinedSum = 0L;
			long errorSum = 0L;
			lock (bucket.Lock)
			{
				for (int i = 0; i < 60; i++)
				{
					if (nowSec - bucket.BucketSecond[i] < 60)
					{
						totalSum += bucket.BucketTotal[i];
						undefinedSum += bucket.BucketUndefined[i];
						errorSum += bucket.BucketError[i];
					}
				}
			}
			if (totalSum > 0 || undefinedSum > 0 || errorSum > 0)
			{
				result[kv.Key] = new ProcessorPacketRateSnapshot
				{
					total_per_sec = (double)totalSum / 60.0,
					undefined_per_sec = (double)undefinedSum / 60.0,
					error_per_sec = (double)errorSum / 60.0
				};
			}
		}
		return result;
	}
}
