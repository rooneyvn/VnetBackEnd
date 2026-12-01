using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.Models.LastPhoto;
using VNET_MEDIA_SERVER.Services;

namespace VNET_MEDIA_SERVER.Controllers;

public class LastPhotoController : MediaControllerBase
{
	private readonly LastPhotoService _lastPhotoService;

	public LastPhotoController(LastPhotoService lastPhotoService, ILogger<LastPhotoController> logger)
		: base(logger)
	{
		_lastPhotoService = lastPhotoService;
	}

	[AcceptVerbs(new string[] { "GET", "HEAD" }, Route = "/lastphoto")]
	public IActionResult GetLastPhotos([FromQuery] string? imeis, [FromQuery] string? imei, [FromQuery] string? prefix)
	{
		string imeis2 = imeis;
		string imei2 = imei;
		string prefix2 = prefix;
		return Execute(delegate
		{
			LastPhotoResponse lastPhotos = _lastPhotoService.GetLastPhotos(string.IsNullOrEmpty(imeis2) ? imei2 : imeis2, prefix2);
			return StatusCode(lastPhotos.status, lastPhotos);
		});
	}
}
