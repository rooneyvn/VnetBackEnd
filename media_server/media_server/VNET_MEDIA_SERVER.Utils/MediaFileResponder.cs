using System;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace VNET_MEDIA_SERVER.Utils;

public class MediaFileResponder
{
	public const string IMMUTABLE_CACHE_CONTROL = "public, max-age=31536000, immutable";

	public const string NO_CACHE_CONTROL = "no-cache";

	private const string X_ACCEL_REDIRECT_HEADER = "X-Accel-Redirect";

	private const char PATH_SEPARATOR = '/';

	private readonly SystemConfig _config;

	public MediaFileResponder(SystemConfig config)
	{
		_config = config;
	}

	public IActionResult Send(HttpResponse response, string filePath, string contentType, string? cacheControl, string? downloadName = null)
	{
		if (cacheControl != null)
		{
			response.Headers[HeaderNames.CacheControl] = cacheControl;
		}
		if (_config.use_x_accel_redirect)
		{
			return RedirectToNginx(response, filePath, contentType, downloadName);
		}
		PhysicalFileResult result = new PhysicalFileResult(filePath, contentType)
		{
			LastModified = File.GetLastWriteTimeUtc(filePath),
			EnableRangeProcessing = true
		};
		if (downloadName != null)
		{
			result.FileDownloadName = downloadName;
		}
		return result;
	}

	private IActionResult RedirectToNginx(HttpResponse response, string filePath, string contentType, string? downloadName)
	{
		response.Headers["X-Accel-Redirect"] = _config.x_accel_prefix + EncodePath(filePath);
		response.ContentType = contentType;
		if (downloadName != null)
		{
			ContentDispositionHeaderValue disposition = new ContentDispositionHeaderValue("attachment");
			disposition.SetHttpFileName(downloadName);
			response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
		}
		return new EmptyResult();
	}

	private static string EncodePath(string filePath)
	{
		string[] segments = filePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
		return "/" + string.Join('/', segments.Select(Uri.EscapeDataString));
	}
}
