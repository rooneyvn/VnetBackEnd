using System;
using System.Diagnostics;
using System.Threading;
using VNET_AT_Backend.Models.Monitoring;

namespace VNET_AT_Backend.Main;

public static class TcpIdleConnectionReaper
{
	public const int DEFAULT_IDLE_TIMEOUT_SECONDS = 3600;

	public const int MIN_IDLE_TIMEOUT_SECONDS = 300;

	public const int MAX_REAP_PER_RUN = 10000;

	private static long _reapedTotal;

	private static long _reapedLastRun;

	private static long _scannedLastRun;

	private static long _idleFoundLastRun;

	private static long _lastRunAtUtc;

	private static long _lastRunDurationMs;

	private static int _cappedLastRun;

	public static void Run()
	{
		if (Program.TCP_IDLE_CLEANUP_ENABLED)
		{
			Stopwatch watch = Stopwatch.StartNew();
			TcpIdleScanResult scan = TcpConnectionStats.GetIdleCandidates(GetIdleTimeoutSeconds(), 10000);
			long reaped = DisconnectCandidates(scan);
			watch.Stop();
			RecordRun(scan, reaped, watch.ElapsedMilliseconds);
			PrintRunLog(scan, reaped, watch.ElapsedMilliseconds);
		}
	}

	public static TcpIdleCleanupStatus GetStatus()
	{
		return new TcpIdleCleanupStatus
		{
			enabled = Program.TCP_IDLE_CLEANUP_ENABLED,
			idle_timeout_seconds = GetIdleTimeoutSeconds(),
			max_reap_per_run = 10000,
			reaped_total_since_start = Interlocked.Read(ref _reapedTotal),
			reaped_last_run = Interlocked.Read(ref _reapedLastRun),
			scanned_last_run = Interlocked.Read(ref _scannedLastRun),
			idle_found_last_run = Interlocked.Read(ref _idleFoundLastRun),
			last_run_at_utc = Interlocked.Read(ref _lastRunAtUtc),
			last_run_duration_ms = Interlocked.Read(ref _lastRunDurationMs),
			capped_last_run = (Volatile.Read(ref _cappedLastRun) == 1)
		};
	}

	public static int GetIdleTimeoutSeconds()
	{
		int configured = Program.TCP_IDLE_TIMEOUT_SECONDS;
		if (configured >= 300)
		{
			return configured;
		}
		return 300;
	}

	private static long DisconnectCandidates(TcpIdleScanResult scan)
	{
		long reaped = 0L;
		foreach (TcpIdleCandidate candidate in scan.candidates)
		{
			try
			{
				candidate.disconnect(candidate.client, "idle_timeout");
				reaped++;
			}
			catch (Exception ex)
			{
				Logger.exLog(candidate.client, "TcpIdleConnectionReaper disconnect failed: " + ex);
			}
		}
		return reaped;
	}

	private static void RecordRun(TcpIdleScanResult scan, long reaped, long durationMs)
	{
		Interlocked.Add(ref _reapedTotal, reaped);
		Interlocked.Exchange(ref _reapedLastRun, reaped);
		Interlocked.Exchange(ref _scannedLastRun, scan.scanned_count);
		Interlocked.Exchange(ref _idleFoundLastRun, scan.idle_count);
		Interlocked.Exchange(ref _lastRunAtUtc, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
		Interlocked.Exchange(ref _lastRunDurationMs, durationMs);
		Volatile.Write(ref _cappedLastRun, (scan.idle_count > scan.candidates.Count) ? 1 : 0);
	}

	private static void PrintRunLog(TcpIdleScanResult scan, long reaped, long durationMs)
	{
		if (reaped != 0L)
		{
			long remaining = scan.idle_count - reaped;
			string message = $"TCP idle cleanup: closed {reaped} connection(s) idle > {GetIdleTimeoutSeconds()}s, scanned {scan.scanned_count} in {durationMs}ms";
			if (remaining > 0)
			{
				message += $", {remaining} idle connection(s) left for next run";
			}
			Logger.PrintLog(message, ConsoleColor.Yellow);
		}
	}
}
