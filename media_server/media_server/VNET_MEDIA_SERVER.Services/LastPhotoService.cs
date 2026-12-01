using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VNET_MEDIA_SERVER.Dataflows;
using VNET_MEDIA_SERVER.Models;
using VNET_MEDIA_SERVER.Models.LastPhoto;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Services;

public class LastPhotoService
{
	private const char IMEI_SEPARATOR = ',';

	private const string IMAGE_URL_FORMAT = "/image?imei={0}&filename={1}";

	private readonly LatestImageIndex _latestIndex;

	private readonly ExifInfoReader _exifReader;

	private readonly int _maxParallelism;

	public LastPhotoService(LatestImageIndex latestIndex, ExifInfoReader exifReader, SystemConfig config)
	{
		_latestIndex = latestIndex;
		_exifReader = exifReader;
		_maxParallelism = config.lastphoto_max_parallelism;
	}

	public LastPhotoResponse GetLastPhotos(string? imeis, string? channel)
	{
		string channel2 = channel;
		if (string.IsNullOrEmpty(imeis))
		{
			return new LastPhotoResponse
			{
				status = 400,
				message = "imeis parameter required"
			};
		}
		string[] imeiList = imeis.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		List<LastPhotoItem>[] photosByImei = new List<LastPhotoItem>[imeiList.Length];
		ParallelOptions options = new ParallelOptions
		{
			MaxDegreeOfParallelism = _maxParallelism
		};
		Parallel.For(0, imeiList.Length, options, delegate(int index)
		{
			photosByImei[index] = BuildPhotosForImei(imeiList[index], channel2 ?? string.Empty);
		});
		return new LastPhotoResponse
		{
			data = photosByImei.SelectMany((List<LastPhotoItem> photos) => photos).ToList()
		};
	}

	private List<LastPhotoItem> BuildPhotosForImei(string imei, string channel)
	{
		List<LastPhotoItem> photos = new List<LastPhotoItem>();
		if (PathGuard.IsUnsafePathPart(imei))
		{
			return photos;
		}
		Dictionary<string, LatestImageEntry> latestByCamera = new Dictionary<string, LatestImageEntry>(StringComparer.Ordinal);
		foreach (LatestImageEntry entry3 in _latestIndex.GetLatestForImei(imei, channel).Values)
		{
			int cameraId = ChannelName.ExtractCameraId(entry3.channel);
			string key = ((cameraId > 0) ? ("#" + cameraId) : entry3.channel);
			latestByCamera.TryGetValue(key, out var current);
			if (entry3.IsNewerThan(current))
			{
				latestByCamera[key] = entry3;
			}
		}
		foreach (LatestImageEntry entry2 in latestByCamera.Values.OrderBy<LatestImageEntry, string>((LatestImageEntry entry) => entry.channel, StringComparer.Ordinal))
		{
			ParsedImageName parsed = ImageFileName.Parse(entry2.file_name);
			if (parsed != null)
			{
				photos.Add(BuildPhoto(imei, entry2, parsed));
			}
		}
		return photos;
	}

	private LastPhotoItem BuildPhoto(string imei, LatestImageEntry entry, ParsedImageName parsed)
	{
		ImageInfo info = entry.cached_info ?? (entry.cached_info = _exifReader.Resolve(parsed, entry.file_path));
		return new LastPhotoItem
		{
			camera_id = ChannelName.ExtractCameraId(entry.channel),
			timestamp_utc = VnTime.ToUnixUtc(parsed.timestamp),
			latitude = info.latitude.GetValueOrDefault(),
			longitude = info.longitude.GetValueOrDefault(),
			image_url = ImageUrl.Build(imei, entry.file_name),
			camera_name = entry.channel,
			device_imei = imei,
			driver_name = (info.driver_name ?? string.Empty),
			driver_license = (info.driver_license ?? string.Empty),
			speed = (((double?)parsed.speed) ?? 0.0)
		};
	}
}
