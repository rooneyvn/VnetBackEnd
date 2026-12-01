using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using VNET_MEDIA_SERVER.DAO;
using VNET_MEDIA_SERVER.Exceptions;
using VNET_MEDIA_SERVER.Models;
using VNET_MEDIA_SERVER.Models.Video;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Services;

public class VideoService
{
	private const string DEFAULT_CONTENT_TYPE = "application/octet-stream";

	private static readonly Dictionary<string, string> VIDEO_CONTENT_TYPES = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		[".mp4"] = "video/mp4",
		[".avi"] = "video/x-msvideo",
		[".mkv"] = "video/x-matroska",
		[".mov"] = "video/quicktime",
		[".wmv"] = "video/x-ms-wmv",
		[".flv"] = "video/x-flv",
		[".webm"] = "video/webm"
	};

	private readonly ImageStorage _storage;

	private readonly SystemConfig _config;

	public VideoService(ImageStorage storage, SystemConfig config)
	{
		_storage = storage;
		_config = config;
	}

	public VideoFileResponse FindVideo(string? imei, string? fileName)
	{
		ValidateVideoParams(imei, fileName);
		FileInfo file = _storage.GetVideoFile(imei, fileName) ?? throw new MediaRequestException(404, "Video file not found");
		if (ClassifyUpload(file) == "uploading")
		{
			throw new MediaRequestException(409, "Video is still uploading");
		}
		string extension = Path.GetExtension(fileName).ToLowerInvariant();
		return new VideoFileResponse
		{
			file_path = file.FullName,
			content_type = VIDEO_CONTENT_TYPES.GetValueOrDefault(extension, "application/octet-stream"),
			download_name = fileName
		};
	}

	public VideoStatusResponse GetVideoStatus(string? imei, string? fileName)
	{
		ValidateVideoParams(imei, fileName);
		VideoStatusResponse response = new VideoStatusResponse
		{
			imei = imei,
			filename = fileName
		};
		FileInfo file = _storage.GetVideoFile(imei, fileName);
		if (file == null)
		{
			return response;
		}
		response.status = ClassifyUpload(file);
		response.size = file.Length;
		// Luon hien thi theo gio VN (GMT+7), khong phu thuoc mui gio cua server
		response.last_modified = (file.LastWriteTimeUtc + MediaConstants.VN_UTC_OFFSET).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
		return response;
	}

	private string ClassifyUpload(FileInfo file)
	{
		if (file.Length == 0L)
		{
			return "uploading";
		}
		DateTime stableSince = DateTime.UtcNow.AddSeconds(-_config.video_stable_seconds);
		if (!(file.LastWriteTimeUtc > stableSince))
		{
			return "ready";
		}
		return "uploading";
	}

	private static void ValidateVideoParams(string? imei, string? fileName)
	{
		if (string.IsNullOrEmpty(imei))
		{
			throw new MediaRequestException(400, "Missing imei parameter");
		}
		if (string.IsNullOrEmpty(fileName))
		{
			throw new MediaRequestException(400, "Missing filename parameter");
		}
		if (PathGuard.IsUnsafePathPart(fileName))
		{
			throw new MediaRequestException(400, "Invalid filename");
		}
		if (PathGuard.IsUnsafePathPart(imei))
		{
			throw new MediaRequestException(400, "Invalid imei");
		}
	}
}
