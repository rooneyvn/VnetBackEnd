using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.Models.Video;
using VNET_MEDIA_SERVER.Services;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Controllers;

public class VideoController : MediaControllerBase
{
	private readonly VideoService _videoService;

	private readonly MediaFileResponder _fileResponder;

	public VideoController(VideoService videoService, MediaFileResponder fileResponder, ILogger<VideoController> logger)
		: base(logger)
	{
		_videoService = videoService;
		_fileResponder = fileResponder;
	}

	[AcceptVerbs(new string[] { "GET", "HEAD" }, Route = "/download-video")]
	public IActionResult DownloadVideo([FromQuery] string? imei, [FromQuery] string? filename)
	{
		string imei2 = imei;
		string filename2 = filename;
		return Execute(delegate
		{
			VideoFileResponse videoFileResponse = _videoService.FindVideo(imei2, filename2);
			return _fileResponder.Send(base.Response, videoFileResponse.file_path, videoFileResponse.content_type, null, videoFileResponse.download_name);
		});
	}

	[HttpGet("/video-status")]
	public IActionResult GetVideoStatus([FromQuery] string? imei, [FromQuery] string? filename)
	{
		string imei2 = imei;
		string filename2 = filename;
		return Execute(() => Ok(_videoService.GetVideoStatus(imei2, filename2)));
	}
}
