using System;
using System.IO;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.DAO;
using VNET_MEDIA_SERVER.Dataflows;
using VNET_MEDIA_SERVER.Services;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER;

public class Program
{
	private const int MIN_WORKER_THREADS_PER_CORE = 8;

	public static void Main(string[] args)
	{
		SystemConfig config = SystemConfig.Load(Path.Combine(AppContext.BaseDirectory, "config.txt"));
		ConfigureThreadPool();
		WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
		builder.WebHost.UseUrls(config.listen_url);
		ConfigureLogging(builder.Logging, config);
		RegisterServices(builder.Services, config);
		WebApplication app = builder.Build();
		app.Services.GetRequiredService<ImageStorage>().LogConfiguredDirs();
		if (IsRequestStatsEnabled(config))
		{
			app.UseMiddleware<RequestStatsMiddleware>(Array.Empty<object>());
		}
		app.MapControllers();
		app.Run();
	}

	private static void RegisterServices(IServiceCollection services, SystemConfig config)
	{
		services.AddSingleton(config);
		services.AddSingleton<ImageStorage>();
		services.AddSingleton<LatestImageIndex>();
		services.AddSingleton<ExifInfoReader>();
		services.AddSingleton<MediaFileResponder>();
		services.AddSingleton<ImageService>();
		services.AddSingleton<LastPhotoService>();
		services.AddSingleton<VideoService>();
		services.AddSingleton<DebugScanService>();
		if (IsRequestStatsEnabled(config))
		{
			services.AddSingleton<RequestStatsCollector>();
			services.AddHostedService<RequestStatsReporter>();
		}
		services.AddControllers().AddJsonOptions(delegate(JsonOptions options)
		{
			options.JsonSerializerOptions.PropertyNamingPolicy = null;
		});
	}

	private static void ConfigureLogging(ILoggingBuilder logging, SystemConfig config)
	{
		LogLevel level;
		LogLevel minimumLevel = (Enum.TryParse<LogLevel>(config.log_level, ignoreCase: true, out level) ? level : LogLevel.Information);
		logging.SetMinimumLevel(minimumLevel);
		logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
		if (bool.TryParse(config.log_color, out var forceColor))
		{
			ConsoleColorizer.enabled = forceColor;
		}
	}

	private static bool IsRequestStatsEnabled(SystemConfig config)
	{
		return config.request_stats_interval_seconds > 0;
	}

	private static void ConfigureThreadPool()
	{
		ThreadPool.GetMinThreads(out var workerThreads, out var ioThreads);
		int desiredWorkers = Environment.ProcessorCount * 8;
		ThreadPool.SetMinThreads(Math.Max(workerThreads, desiredWorkers), ioThreads);
	}
}
