using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using VNET_MEDIA_SERVER.Dataflows;

namespace VNET_MEDIA_SERVER.Utils;

public class RequestStatsMiddleware
{
	private const string UNMATCHED_ENDPOINT = "(unmatched)";

	private const char ROUTE_PREFIX = '/';

	private readonly RequestDelegate _next;

	private readonly RequestStatsCollector _collector;

	public RequestStatsMiddleware(RequestDelegate next, RequestStatsCollector collector)
	{
		_next = next;
		_collector = collector;
	}

	public async Task InvokeAsync(HttpContext context)
	{
		long startTimestamp = Stopwatch.GetTimestamp();
		int statusCode = 500;
		try
		{
			await _next(context);
			statusCode = context.Response.StatusCode;
		}
		finally
		{
			long elapsedMs = (long)Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
			_collector.Record(GetEndpointName(context), statusCode, elapsedMs);
		}
	}

	private static string GetEndpointName(HttpContext context)
	{
		if (context.GetEndpoint() is RouteEndpoint routeEndpoint)
		{
			RoutePattern routePattern = routeEndpoint.RoutePattern;
			if (routePattern != null)
			{
				string rawText = routePattern.RawText;
				if (rawText != null)
				{
					return "/" + rawText.TrimStart('/');
				}
			}
		}
		return "(unmatched)";
	}
}
