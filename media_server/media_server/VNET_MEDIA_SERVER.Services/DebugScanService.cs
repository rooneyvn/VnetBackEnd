using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VNET_MEDIA_SERVER.DAO;
using VNET_MEDIA_SERVER.Exceptions;
using VNET_MEDIA_SERVER.Models;
using VNET_MEDIA_SERVER.Models.DebugScan;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Services;

public class DebugScanService
{
	private const int DEFAULT_LIMIT = 5;

	private const string OLD_FORMAT_LABEL = "cu";

	private const string NEW_FORMAT_LABEL = "moi";

	private const string OLD_FORMAT_REASON = "khong khop {channel}_{yyMMdd-HHmmss}_...";

	private const string NEW_FORMAT_REASON = "khong khop {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{name}_{license}";

	private readonly ImageStorage _storage;

	public DebugScanService(ImageStorage storage)
	{
		_storage = storage;
	}

	public DebugScanResponse Scan(string? imei, string? limitText)
	{
		string trimmedImei = (imei ?? string.Empty).Trim();
		if (trimmedImei.Length > 0 && PathGuard.IsUnsafePathPart(trimmedImei))
		{
			throw new MediaRequestException(400, "Invalid imei");
		}
		int parsedLimit;
		int limit = ((int.TryParse(limitText, out parsedLimit) && parsedLimit >= 1) ? parsedLimit : 5);
		DebugScanResponse response = new DebugScanResponse();
		foreach (string baseDir in _storage.base_dirs)
		{
			response.base_dirs.Add(ScanBaseDir(baseDir, trimmedImei, limit));
		}
		return response;
	}

	private DebugScanBaseDir ScanBaseDir(string baseDir, string imei, int limit)
	{
		DebugScanBaseDir entry = new DebugScanBaseDir
		{
			path = baseDir,
			exists = Directory.Exists(baseDir)
		};
		if (!entry.exists)
		{
			return entry;
		}
		if (!_storage.TryListSortedEntries(baseDir, out List<string> children, out string error))
		{
			entry.error = error;
			return entry;
		}
		entry.child_count = children.Count;
		entry.children_sample = children.Take(limit).ToList();
		if (imei.Length > 0)
		{
			ScanImeiDir(entry, Path.Combine(baseDir, imei), limit);
		}
		return entry;
	}

	private void ScanImeiDir(DebugScanBaseDir entry, string imeiDir, int limit)
	{
		string imeiDir2 = imeiDir;
		entry.imei_dir = imeiDir2;
		entry.imei_dir_exists = Directory.Exists(imeiDir2);
		if (!entry.imei_dir_exists.GetValueOrDefault())
		{
			return;
		}
		if (!_storage.TryListSortedEntries(imeiDir2, out List<string> dateDirs, out string error))
		{
			entry.error = error;
			return;
		}
		entry.date_dir_count = dateDirs.Count;
		entry.date_dirs_sample = dateDirs.Take(limit).ToList();
		entry.date_dirs = (from name in dateDirs.Take(limit)
			select ScanDateDir(imeiDir2, name, limit)).ToList();
	}

	private DebugScanDateDir ScanDateDir(string imeiDir, string dateDir, int limit)
	{
		string dirPath = Path.Combine(imeiDir, dateDir);
		if (!Directory.Exists(dirPath))
		{
			return new DebugScanDateDir
			{
				name = dateDir,
				is_dir = false
			};
		}
		List<string> matched = _storage.ListImageFileNames(dirPath);
		matched.Sort(StringComparer.Ordinal);
		_storage.TryListSortedEntries(dirPath, out List<string> allEntries, out string _);
		DebugScanDateDir debugScanDateDir = new DebugScanDateDir();
		debugScanDateDir.name = dateDir;
		debugScanDateDir.is_dir = true;
		debugScanDateDir.file_count_all = allEntries.Count;
		debugScanDateDir.file_count_matched_patterns = matched.Count;
		debugScanDateDir.files_sample = allEntries.Take(limit).ToList();
		debugScanDateDir.parse_check = matched.Take(limit).Select(DescribeFileName).ToList();
		return debugScanDateDir;
	}

	private static object DescribeFileName(string fileName)
	{
		bool isOld = ImageFileName.IsOldFormat(fileName);
		string format = (isOld ? "cu" : "moi");
		ParsedImageName parsed = ImageFileName.Parse(fileName);
		if (parsed == null)
		{
			return new ParseCheckFailed
			{
				filename = fileName,
				format = format,
				reason = (isOld ? "khong khop {channel}_{yyMMdd-HHmmss}_..." : "khong khop {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{name}_{license}")
			};
		}
		return new ParseCheckSucceeded
		{
			filename = fileName,
			format = format,
			channel = parsed.channel,
			timestamp = parsed.timestamp_text,
			date_dir_mong_doi = parsed.date_dir,
			latitude = parsed.latitude,
			longitude = parsed.longitude,
			speed = parsed.speed,
			driver_name = parsed.driver_name,
			driver_license = parsed.driver_license
		};
	}
}
