using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.Services;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Controllers;

public class DebugScanController : MediaControllerBase
{
	private readonly DebugScanService _debugScanService;

	private readonly SystemConfig _config;

	public DebugScanController(DebugScanService debugScanService, SystemConfig config, ILogger<DebugScanController> logger)
		: base(logger)
	{
		_debugScanService = debugScanService;
		_config = config;
	}

	[AcceptVerbs(new string[] { "GET", "HEAD" }, Route = "/debug-scan")]
	public IActionResult Scan([FromQuery] string? imei, [FromQuery] string? limit)
	{
		string imei2 = imei;
		string limit2 = limit;
		return Execute(delegate
		{
			AdminKeyGuard.Require(base.Request, _config);
			return Ok(_debugScanService.Scan(imei2, limit2));
		});
	}
}
