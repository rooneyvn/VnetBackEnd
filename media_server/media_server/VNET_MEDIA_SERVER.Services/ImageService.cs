using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.DAO;
using VNET_MEDIA_SERVER.Dataflows;
using VNET_MEDIA_SERVER.Exceptions;
using VNET_MEDIA_SERVER.Models;
using VNET_MEDIA_SERVER.Models.Image;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Services;

public class ImageService
{
	private const string PARSE_FILENAME_ERROR = "Cannot parse filename format. Expected: {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{driver_name}_{driver_license}.jpg or {channel}_{yyMMdd-HHmmss}_..._....jpeg";

	private const string IMAGE_URL_FORMAT = "/image?imei={0}&filename={1}";

	private readonly ImageStorage _storage;

	private readonly LatestImageIndex _latestIndex;

	private readonly ExifInfoReader _exifReader;

	private readonly ILogger<ImageService> _logger;

	private readonly int _maxQueryDays;

	public ImageService(ImageStorage storage, LatestImageIndex latestIndex, ExifInfoReader exifReader, SystemConfig config, ILogger<ImageService> logger)
	{
		_maxQueryDays = config.images_max_days;
		_storage = storage;
		_latestIndex = latestIndex;
		_exifReader = exifReader;
		_logger = logger;
	}

	public string FindLatestImagePath(string? imei, string? channel)
	{
		string validImei = RequireSafeImei(imei);
		LatestImageEntry newest = null;
		foreach (LatestImageEntry entry in _latestIndex.GetLatestForImei(validImei, channel ?? string.Empty).Values)
		{
			if (entry.IsNewerThan(newest))
			{
				newest = entry;
			}
		}
		if (newest == null)
		{
			throw new MediaRequestException(404, "No file found");
		}
		string dateDir = Path.GetFileName(Path.GetDirectoryName(newest.file_path)) ?? string.Empty;
		return _storage.FindImagePath(validImei, dateDir, newest.file_name) ?? throw new MediaRequestException(404, "No file found");
	}

	public string FindImagePath(string? imei, string? fileName)
	{
		(string, string, ParsedImageName) request = ParseImageRequest(imei, fileName);
		return _storage.FindImagePath(request.Item1, request.Item3.date_dir, request.Item2) ?? throw new MediaRequestException(404, "Image file not found");
	}

	public ImageDeleteResponse DeleteImage(string? imei, string? fileName)
	{
		(string, string, ParsedImageName) request = ParseImageRequest(imei, fileName);
		int deletedCount = _storage.SoftDeleteImage(request.Item1, request.Item3.date_dir, request.Item2);
		if (deletedCount == 0)
		{
			throw new MediaRequestException(404, "Image file not found");
		}
		_logger.LogInformation("Da xoa mem anh imei={Imei} filename={FileName} ({Count} file)", request.Item1, request.Item2, deletedCount);
		return new ImageDeleteResponse
		{
			imei = request.Item1,
			filename = request.Item2,
			deleted_count = deletedCount
		};
	}

	private static (string imei, string file_name, ParsedImageName parsed) ParseImageRequest(string? imei, string? fileName)
	{
		if (string.IsNullOrEmpty(imei))
		{
			throw new MediaRequestException(400, "Missing imei parameter");
		}
		if (string.IsNullOrEmpty(fileName))
		{
			throw new MediaRequestException(400, "Missing filename parameter");
		}
		fileName = Uri.UnescapeDataString(fileName);
		if (PathGuard.IsUnsafePathPart(fileName))
		{
			throw new MediaRequestException(400, "Invalid filename");
		}
		if (PathGuard.IsUnsafePathPart(imei))
		{
			throw new MediaRequestException(400, "Invalid imei");
		}
		ParsedImageName parsed = ImageFileName.Parse(fileName) ?? throw new MediaRequestException(400, "Cannot parse filename format. Expected: {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{driver_name}_{driver_license}.jpg or {channel}_{yyMMdd-HHmmss}_..._....jpeg");
		return (imei, fileName, parsed);
	}

	public ImageListResponse ListImages(ImageListRequest request)
	{
		ImageListQuery query = ImageListQueryParser.Parse(request, _maxQueryDays);
		ImageListResponse response = new ImageListResponse
		{
			page_size = query.page_size,
			page_no = query.page_no
		};
		if (!_storage.ImeiDirExistsInAnyBase(query.imei))
		{
			_logger.LogDebug("/images imei={Imei}: khong co thu muc imei trong base dir nao", query.imei);
			return response;
		}
		List<ImageCandidate> candidates = CollectCandidates(query);
		SortAndNumber(candidates, query.is_descending);
		List<ImageCandidate> page = Paginate(candidates, query, response);
		response.images = page.Select((ImageCandidate candidate) => BuildItem(candidate, query.imei)).ToList();
		return response;
	}

	private List<ImageCandidate> CollectCandidates(ImageListQuery query)
	{
		List<string> wantedDateDirs = ImageListQueryParser.DateDirsInRange(query.time_from, query.time_to);
		Dictionary<string, ImageCandidate> candidatesByName = new Dictionary<string, ImageCandidate>(StringComparer.Ordinal);
		foreach (string baseDir in _storage.base_dirs)
		{
			string imeiDir = Path.Combine(baseDir, query.imei);
			foreach (string dateDir in wantedDateDirs)
			{
				AddCandidatesFromDir(Path.Combine(imeiDir, dateDir), query, candidatesByName);
			}
		}
		return candidatesByName.Values.ToList();
	}

	private void AddCandidatesFromDir(string dirPath, ImageListQuery query, Dictionary<string, ImageCandidate> candidatesByName)
	{
		foreach (string fileName in _storage.ListImageFileNames(dirPath))
		{
			if (!candidatesByName.ContainsKey(fileName))
			{
				ParsedImageName parsed = ImageFileName.Parse(fileName, query.channel);
				if (parsed != null && !(parsed.timestamp < query.time_from) && !(parsed.timestamp > query.time_to))
				{
					candidatesByName[fileName] = new ImageCandidate
					{
						file_path = Path.Combine(dirPath, fileName),
						file_name = fileName,
						parsed = parsed
					};
				}
			}
		}
	}

	private static void SortAndNumber(List<ImageCandidate> candidates, bool isDescending)
	{
		IOrderedEnumerable<ImageCandidate> ordered = (isDescending ? candidates.OrderByDescending((ImageCandidate candidate) => candidate.parsed.timestamp) : candidates.OrderBy((ImageCandidate candidate) => candidate.parsed.timestamp));
		List<ImageCandidate> sorted = ordered.ThenBy<ImageCandidate, string>((ImageCandidate candidate) => candidate.parsed.channel, StringComparer.Ordinal).ToList();
		candidates.Clear();
		candidates.AddRange(sorted);
		for (int i = 0; i < candidates.Count; i++)
		{
			candidates[i].id = i + 1;
		}
	}

	private static List<ImageCandidate> Paginate(List<ImageCandidate> candidates, ImageListQuery query, ImageListResponse response)
	{
		response.count = candidates.Count;
		int? page_size = query.page_size;
		if (page_size.HasValue)
		{
			int pageSize = page_size.GetValueOrDefault();
			if (pageSize > 0)
			{
				response.total_pages = (candidates.Count + pageSize - 1) / pageSize;
				if (query.page_no > response.total_pages && response.total_pages > 0)
				{
					throw new MediaRequestException(400, $"page_no exceeds total_pages ({response.total_pages})");
				}
				long skip = (long)(query.page_no - 1) * (long)pageSize;
				if (skip < candidates.Count)
				{
					return candidates.Skip((int)skip).Take(pageSize).ToList();
				}
				return new List<ImageCandidate>();
			}
		}
		response.total_pages = ((candidates.Count > 0) ? 1 : 0);
		return candidates;
	}

	private ImageItemResponse BuildItem(ImageCandidate candidate, string imei)
	{
		ParsedImageName parsed = candidate.parsed;
		ImageInfo info = _exifReader.Resolve(parsed, candidate.file_path);
		return new ImageItemResponse
		{
			id = candidate.id,
			filename = candidate.file_name,
			timestamp = parsed.timestamp_text,
			time_stamp_utc = VnTime.ToUnixUtc(parsed.timestamp),
			update_time_utc = _storage.GetUpdateTimeUnixUtc(candidate.file_path),
			latitude = info.latitude,
			longitude = info.longitude,
			speed = parsed.speed,
			camera_name = parsed.channel,
			driver_name = info.driver_name,
			driver_license = info.driver_license,
			image_url = ImageUrl.Build(imei, candidate.file_name)
		};
	}

	private static string RequireSafeImei(string? imei)
	{
		if (string.IsNullOrEmpty(imei))
		{
			throw new MediaRequestException(400, "Missing imei parameter");
		}
		if (PathGuard.IsUnsafePathPart(imei))
		{
			throw new MediaRequestException(400, "Invalid imei");
		}
		return imei;
	}
}
