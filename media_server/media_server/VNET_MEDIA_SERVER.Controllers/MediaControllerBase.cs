using System;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.Exceptions;

namespace VNET_MEDIA_SERVER.Controllers;

public abstract class MediaControllerBase : ControllerBase
{
	private const string TEXT_CONTENT_TYPE = "text/plain; charset=utf-8";

	private const string INTERNAL_ERROR_MESSAGE = "Internal Server Error";

	private readonly ILogger _logger;

	protected MediaControllerBase(ILogger logger)
	{
		_logger = logger;
	}

	protected IActionResult Execute(Func<IActionResult> action)
	{
		try
		{
			return action();
		}
		catch (MediaRequestException ex2)
		{
			return TextResult(ex2.status_code, ex2.Message);
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Loi xu ly {Path}{Query}: {Message}", base.Request.Path, base.Request.QueryString, ex.Message);
			return TextResult(500, "Internal Server Error");
		}
	}

	private static ContentResult TextResult(int statusCode, string message)
	{
		return new ContentResult
		{
			StatusCode = statusCode,
			Content = message,
			ContentType = "text/plain; charset=utf-8"
		};
	}
}
