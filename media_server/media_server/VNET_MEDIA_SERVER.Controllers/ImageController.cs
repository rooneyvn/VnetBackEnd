using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.Models.Image;
using VNET_MEDIA_SERVER.Services;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Controllers;

public class ImageController : MediaControllerBase
{
	private readonly ImageService _imageService;

	private readonly MediaFileResponder _fileResponder;

	private readonly SystemConfig _config;

	public ImageController(ImageService imageService, MediaFileResponder fileResponder, SystemConfig config, ILogger<ImageController> logger)
		: base(logger)
	{
		_imageService = imageService;
		_fileResponder = fileResponder;
		_config = config;
	}

	[AcceptVerbs(new string[] { "GET", "HEAD" }, Route = "/latest-images")]
	public IActionResult GetLatestImage([FromQuery] string? imei, [FromQuery] string? prefix)
	{
		string imei2 = imei;
		string prefix2 = prefix;
		return Execute(() => _fileResponder.Send(base.Response, _imageService.FindLatestImagePath(imei2, prefix2), "image/jpeg", "no-cache"));
	}

	[AcceptVerbs(new string[] { "GET", "HEAD" }, Route = "/image")]
	public IActionResult GetImage([FromQuery] string? imei, [FromQuery] string? filename)
	{
		string imei2 = imei;
		string filename2 = filename;
		return Execute(() => _fileResponder.Send(base.Response, _imageService.FindImagePath(imei2, filename2), "image/jpeg", "public, max-age=31536000, immutable"));
	}

	[HttpDelete("/image")]
	public IActionResult DeleteImage([FromQuery] string? imei, [FromQuery] string? filename)
	{
		string imei2 = imei;
		string filename2 = filename;
		return Execute(delegate
		{
			AdminKeyGuard.Require(base.Request, _config);
			return Ok(_imageService.DeleteImage(imei2, filename2));
		});
	}

	[AcceptVerbs(new string[] { "GET", "HEAD" }, Route = "/images")]
	public IActionResult ListImages([FromQuery] ImageListRequest request)
	{
		ImageListRequest request2 = request;
		return Execute(() => Ok(_imageService.ListImages(request2)));
	}
}
