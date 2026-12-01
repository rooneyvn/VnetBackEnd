using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.Dataflows;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Services;

public class RequestStatsReporter : BackgroundService
{
	private readonly RequestStatsCollector _collector;

	private readonly ILogger<RequestStatsReporter> _logger;

	private readonly TimeSpan _interval;

	public RequestStatsReporter(RequestStatsCollector collector, SystemConfig config, ILogger<RequestStatsReporter> logger)
	{
		_collector = collector;
		_logger = logger;
		_interval = TimeSpan.FromSeconds(config.request_stats_interval_seconds);
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		using PeriodicTimer timer = new PeriodicTimer(_interval);
		try
		{
			while (await timer.WaitForNextTickAsync(stoppingToken))
			{
				Report(_collector.TakeSnapshot());
			}
		}
		catch (OperationCanceledException)
		{
		}
	}

	private void Report(IReadOnlyDictionary<string, EndpointRequestStats> snapshot)
	{
		int intervalSeconds = (int)_interval.TotalSeconds;
		List<KeyValuePair<string, EndpointRequestStats>> endpoints = snapshot.OrderByDescending<KeyValuePair<string, EndpointRequestStats>, long>((KeyValuePair<string, EndpointRequestStats> pair) => pair.Value.total).ToList();
		_logger.LogInformation("[RequestStats] {IntervalSeconds}s qua: tong {Total} request | thanh cong {Success} | that bai {Failed} | loi {Error}", intervalSeconds, ConsoleColorizer.PaintCount(endpoints.Sum((KeyValuePair<string, EndpointRequestStats> pair) => pair.Value.total), "\u001b[36m", bold: true), ConsoleColorizer.PaintCount(endpoints.Sum((KeyValuePair<string, EndpointRequestStats> pair) => pair.Value.success), "\u001b[32m"), ConsoleColorizer.PaintCount(endpoints.Sum((KeyValuePair<string, EndpointRequestStats> pair) => pair.Value.failed), "\u001b[31m"), ConsoleColorizer.PaintCount(endpoints.Sum((KeyValuePair<string, EndpointRequestStats> pair) => pair.Value.error), "\u001b[35m", bold: true));
		foreach (var (endpoint, stats) in endpoints)
		{
			_logger.LogInformation("[RequestStats]   {Endpoint}: {Total} request | thanh cong {Success} | that bai {Failed} | loi {Error} | avg {AvgMs}ms max {MaxMs}ms | status {StatusCounts}", ConsoleColorizer.Paint(endpoint, "\u001b[36m"), stats.total, ConsoleColorizer.PaintCount(stats.success, "\u001b[32m"), ConsoleColorizer.PaintCount(stats.failed, "\u001b[31m"), ConsoleColorizer.PaintCount(stats.error, "\u001b[35m", bold: true), stats.avg_elapsed_ms, ConsoleColorizer.Paint(stats.max_elapsed_ms, "\u001b[33m"), FormatStatusCounts(stats.status_counts));
		}
	}

	private static string FormatStatusCounts(IReadOnlyDictionary<int, long> statusCounts)
	{
		return string.Join(' ', from pair in statusCounts
			orderby pair.Key
			select $"{ConsoleColorizer.PaintStatusCode(pair.Key)}={pair.Value}");
	}
}
