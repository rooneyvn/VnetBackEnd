using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Confluent.Kafka;

namespace VNET_AT_Backend.TransferModule.C08;

public class C08KafkaProducer : IDisposable
{
	private class TopicStat
	{
		public readonly object Lock = new object();

		public long LastSentAtUtc;

		public int LastSentSuccess;

		public int LastSentFailed;

		public readonly long[] BucketSecond = new long[60];

		public readonly int[] BucketSuccess = new int[60];

		public readonly int[] BucketFailed = new int[60];
	}

	private const int C08_TIMEOUT_SECONDS = 5;

	private IProducer<string, string>? _producer;

	private readonly string _bootstrapServers;

	private bool _disposed;

	private bool _initialized;

	private const int STATS_RING_SIZE = 60;

	private readonly ConcurrentDictionary<string, TopicStat> _topicStats = new ConcurrentDictionary<string, TopicStat>();

	public bool IsInitialized => _initialized;

	public string? LastInitError { get; private set; }

	public C08KafkaProducer(string bootstrapServers)
	{
		_bootstrapServers = bootstrapServers;
	}

	public bool TryInitialize()
	{
		try
		{
			ProducerConfig config = new ProducerConfig
			{
				BootstrapServers = _bootstrapServers,
				MessageTimeoutMs = 5000,
				RequestTimeoutMs = 5000,
				SocketTimeoutMs = 5000,
				RetryBackoffMs = 200,
				MessageMaxBytes = 10485760
			};
			Task<IProducer<string, string>> buildTask = Task.Run(() => new ProducerBuilder<string, string>(config).Build());
			if (!buildTask.Wait(TimeSpan.FromSeconds(5.0)))
			{
				_initialized = false;
				LastInitError = $"Kafka producer init timeout sau {5}s (broker khong phan hoi hoac mang bi chan).";
				Logger.PrintError($"[C08] Kafka producer init timeout after {5}s. Server: {_bootstrapServers}");
				return false;
			}
			_producer = buildTask.Result;
			_initialized = true;
			LastInitError = null;
			Logger.PrintLog("[C08] Kafka producer initialized. Server: " + _bootstrapServers, ConsoleColor.Green);
			return true;
		}
		catch (AggregateException aex)
		{
			Exception inner = aex.GetBaseException();
			Logger.PrintError("[C08] Kafka producer init failed: " + inner.Message);
			_initialized = false;
			LastInitError = inner.Message;
			return false;
		}
		catch (Exception ex)
		{
			Logger.PrintError("[C08] Kafka producer init failed: " + ex.Message);
			_initialized = false;
			LastInitError = ex.Message;
			return false;
		}
	}

	public async Task<bool> ProduceAsync(string topic, string message)
	{
		if (!_initialized || _producer == null)
		{
			Logger.PrintError("[C08] Producer not initialized, skipping message.");
			RecordSent(topic, 0, 1);
			return false;
		}
		try
		{
			using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
			string key = Guid.NewGuid().ToString();
			DeliveryResult<string, string> result = await _producer.ProduceAsync(topic, new Message<string, string>
			{
				Key = key,
				Value = message
			}, cts.Token);
			bool ok = result.Status == PersistenceStatus.Persisted;
			if (!ok)
			{
				Logger.PrintError($"[C08] Produce to topic `{topic}` failed with status: {result.Status}");
			}
			RecordSent(topic, ok ? 1 : 0, (!ok) ? 1 : 0);
			return ok;
		}
		catch (OperationCanceledException)
		{
			Logger.PrintError($"[C08] Produce to topic `{topic}` timeout after {5}s - bo qua, khong retry.");
			RecordSent(topic, 0, 1);
			return false;
		}
		catch (ProduceException<string, string> ex2)
		{
			Logger.PrintError("[C08] ProduceException topic=`" + topic + "`: " + ex2.Error.Reason);
			RecordSent(topic, 0, 1);
			return false;
		}
		catch (Exception ex)
		{
			Logger.PrintError("[C08] Produce error topic=`" + topic + "`: " + ex.Message);
			RecordSent(topic, 0, 1);
			return false;
		}
	}

	public async Task<int> ProduceBatchAsync(IEnumerable<(string topic, string message)> messages)
	{
		List<(string topic, string message)> list = messages.ToList();
		if (list.Count == 0)
		{
			return 0;
		}
		try
		{
			CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(5.0));
			try
			{
				List<Task<int>> tasks = list.Select(((string topic, string message) m) => ProduceSingleSafeAsync(m.topic, m.message, cts.Token)).ToList();
				int[] results = await Task.WhenAll(tasks);
				RecordBatchResults(list, results);
				int ok = results.Sum();
				int fail = list.Count - ok;
				if (fail > 0)
				{
					Logger.PrintError($"[C08] Batch produce: {ok}/{list.Count} ok, {fail} failed/bypassed (khong retry).");
				}
				return ok;
			}
			finally
			{
				if (cts != null)
				{
					((IDisposable)cts).Dispose();
				}
			}
		}
		catch (OperationCanceledException)
		{
			Logger.PrintError($"[C08] ProduceBatchAsync timeout after {5}s - bo qua batch nay, khong retry. Batch size: {list.Count}. C08 Kafka server co the khong phan hoi.");
			RecordBatchAllFailed(list);
			return 0;
		}
		catch (Exception ex)
		{
			Logger.PrintError("[C08] ProduceBatchAsync unexpected error: " + ex.Message);
			RecordBatchAllFailed(list);
			return 0;
		}
	}

	private async Task<int> ProduceSingleSafeAsync(string topic, string message, CancellationToken ct)
	{
		if (!_initialized || _producer == null)
		{
			return 0;
		}
		try
		{
			ct.ThrowIfCancellationRequested();
			string key = Guid.NewGuid().ToString();
			return ((await _producer.ProduceAsync(topic, new Message<string, string>
			{
				Key = key,
				Value = message
			}, ct)).Status == PersistenceStatus.Persisted) ? 1 : 0;
		}
		catch (OperationCanceledException)
		{
			return 0;
		}
		catch (ProduceException<string, string>)
		{
			return 0;
		}
		catch (Exception)
		{
			return 0;
		}
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_producer?.Flush(TimeSpan.FromSeconds(10.0));
			_producer?.Dispose();
			_disposed = true;
		}
	}

	private void RecordSent(string topic, int successCount, int failedCount)
	{
		if (successCount <= 0 && failedCount <= 0)
		{
			return;
		}
		TopicStat stat = _topicStats.GetOrAdd(topic, (string _) => new TopicStat());
		long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		lock (stat.Lock)
		{
			int idx = (int)(nowSec % 60);
			if (stat.BucketSecond[idx] != nowSec)
			{
				stat.BucketSecond[idx] = nowSec;
				stat.BucketSuccess[idx] = 0;
				stat.BucketFailed[idx] = 0;
			}
			stat.BucketSuccess[idx] += successCount;
			stat.BucketFailed[idx] += failedCount;
			stat.LastSentAtUtc = nowSec;
			stat.LastSentSuccess = successCount;
			stat.LastSentFailed = failedCount;
		}
	}

	private void RecordBatchResults(List<(string topic, string message)> list, int[] results)
	{
		Dictionary<string, int> successByTopic = new Dictionary<string, int>();
		Dictionary<string, int> failedByTopic = new Dictionary<string, int>();
		for (int i = 0; i < list.Count; i++)
		{
			Dictionary<string, int> dict = ((results[i] == 1) ? successByTopic : failedByTopic);
			dict[list[i].topic] = dict.GetValueOrDefault(list[i].topic) + 1;
		}
		foreach (string topic in successByTopic.Keys.Union(failedByTopic.Keys))
		{
			RecordSent(topic, successByTopic.GetValueOrDefault(topic), failedByTopic.GetValueOrDefault(topic));
		}
	}

	private void RecordBatchAllFailed(List<(string topic, string message)> list)
	{
		Dictionary<string, int> failedByTopic = new Dictionary<string, int>();
		foreach (var i in list)
		{
			failedByTopic[i.topic] = failedByTopic.GetValueOrDefault(i.topic) + 1;
		}
		foreach (KeyValuePair<string, int> kv in failedByTopic)
		{
			RecordSent(kv.Key, 0, kv.Value);
		}
	}

	public C08TopicStatSnapshot? GetTopicStat(string topic)
	{
		if (!_topicStats.TryGetValue(topic, out TopicStat stat))
		{
			return null;
		}
		long nowSec = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		lock (stat.Lock)
		{
			int mpmSuccess = 0;
			int mpmFailed = 0;
			for (int i = 0; i < 60; i++)
			{
				if (nowSec - stat.BucketSecond[i] < 60)
				{
					mpmSuccess += stat.BucketSuccess[i];
					mpmFailed += stat.BucketFailed[i];
				}
			}
			return new C08TopicStatSnapshot
			{
				last_sent_at_utc = stat.LastSentAtUtc,
				last_sent_at = DateTimeOffset.FromUnixTimeSeconds(stat.LastSentAtUtc).UtcDateTime.AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss"),
				last_sent_total = stat.LastSentSuccess + stat.LastSentFailed,
				last_sent_success = stat.LastSentSuccess,
				last_sent_failed = stat.LastSentFailed,
				mpm_total = mpmSuccess + mpmFailed,
				mpm_success = mpmSuccess,
				mpm_failed = mpmFailed
			};
		}
	}
}
