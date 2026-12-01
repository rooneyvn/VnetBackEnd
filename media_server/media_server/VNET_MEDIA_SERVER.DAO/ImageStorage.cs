using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.Models;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.DAO;

public class ImageStorage
{
	private const char HIDDEN_ENTRY_PREFIX = '.';

	private const int STARTUP_SAMPLE_SIZE = 5;

	private const string DELETED_IMAGES_DIR_NAME = "deleted_images";

	private readonly SystemConfig _config;

	private readonly ILogger<ImageStorage> _logger;

	public IReadOnlyList<string> base_dirs => _config.media_base_dirs;

	public ImageStorage(SystemConfig config, ILogger<ImageStorage> logger)
	{
		_config = config;
		_logger = logger;
	}

	public bool ImeiDirExistsInAnyBase(string imei)
	{
		string imei2 = imei;
		return base_dirs.Any((string baseDir) => Directory.Exists(Path.Combine(baseDir, imei2)));
	}

	public List<string> ListSubdirectoryNames(string dirPath)
	{
		string dirPath2 = dirPath;
		return SafeList(dirPath2, () => (from name in Directory.EnumerateDirectories(dirPath2).Select(Path.GetFileName).OfType<string>()
			where name.Length > 0 && name[0] != '.'
			select name).ToList());
	}

	public List<string> ListImageFileNames(string dirPath)
	{
		string dirPath2 = dirPath;
		return SafeList(dirPath2, () => Directory.EnumerateFiles(dirPath2).Select(Path.GetFileName).OfType<string>()
			.Where(ImageFileName.IsImageFile)
			.ToList());
	}

	public bool TryListSortedEntries(string dirPath, out List<string> entries, out string? error)
	{
		try
		{
			entries = Directory.EnumerateFileSystemEntries(dirPath).Select(Path.GetFileName).OfType<string>()
				.OrderBy<string, string>((string name) => name, StringComparer.Ordinal)
				.ToList();
			error = null;
			return true;
		}
		catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
		{
			entries = new List<string>();
			error = ex.Message;
			return false;
		}
	}

	public DateTime GetLastWriteTimeUtc(string path)
	{
		return Directory.GetLastWriteTimeUtc(path);
	}

	public string? FindImagePath(string imei, string dateDir, string fileName)
	{
		string imei2 = imei;
		string fileName2 = fileName;
		return DateDirCandidates(dateDir).SelectMany((string dir) => base_dirs.Select((string baseDir) => Path.Combine(baseDir, imei2, dir, fileName2))).FirstOrDefault(File.Exists);
	}

	/// <summary>
	/// Sinh cac ten thu muc ngay co the co cho cung 1 ngay: truoc het la chinh dateDir,
	/// sau do la cac dinh dang con lai trong DATE_DIR_FORMATS (yy-MM-dd / yyyy-MM-dd).
	/// (Ban ILSpy xuat ra la state machine viet tay do "yield-return decompiler failed" - da viet lai tuong duong.)
	/// </summary>
	private static IEnumerable<string> DateDirCandidates(string dateDir)
	{
		yield return dateDir;
		if (!DateTime.TryParseExact(dateDir, MediaConstants.DATE_DIR_FORMATS, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day))
		{
			yield break;
		}
		foreach (string format in MediaConstants.DATE_DIR_FORMATS)
		{
			string name = day.ToString(format, CultureInfo.InvariantCulture);
			if (name != dateDir)
			{
				yield return name;
			}
		}
	}

	public int SoftDeleteImage(string imei, string dateDir, string fileName)
	{
		int deletedCount = 0;
		foreach (string baseDir in base_dirs)
		{
			foreach (string dir in DateDirCandidates(dateDir))
			{
				string filePath = Path.Combine(baseDir, imei, dir, fileName);
				if (File.Exists(filePath))
				{
					string targetDir = Path.Combine(GetDeletedImagesDir(baseDir), imei, dir);
					Directory.CreateDirectory(targetDir);
					File.Move(filePath, Path.Combine(targetDir, fileName), overwrite: true);
					deletedCount++;
				}
			}
		}
		return deletedCount;
	}

	public static string GetDeletedImagesDir(string baseDir)
	{
		string trimmedBaseDir = Path.TrimEndingDirectorySeparator(baseDir);
		string parentDir = Path.GetDirectoryName(trimmedBaseDir) ?? trimmedBaseDir;
		return Path.Combine(parentDir, "deleted_images");
	}

	public FileInfo? GetVideoFile(string imei, string fileName)
	{
		FileInfo file = new FileInfo(Path.Combine(_config.video_base_dir, imei, fileName));
		if (!file.Exists)
		{
			return null;
		}
		return file;
	}

	public long GetUpdateTimeUnixUtc(string filePath)
	{
		// Dung gio UTC that cua file -> dung du server dat mui gio nao (ban cu dung gio local va coi la GMT+7)
		return new DateTimeOffset(File.GetLastWriteTimeUtc(filePath), TimeSpan.Zero).ToUnixTimeSeconds();
	}

	public void LogConfiguredDirs()
	{
		_logger.LogInformation("MEDIA_BASE_DIRS ({Count} thu muc), VIDEO_BASE_DIR={VideoDir}", base_dirs.Count, _config.video_base_dir);
		foreach (string baseDir in base_dirs)
		{
			List<string> entries;
			string error;
			if (!Directory.Exists(baseDir))
			{
				_logger.LogWarning("  [KHONG TON TAI] {BaseDir}", baseDir);
			}
			else if (!TryListSortedEntries(baseDir, out entries, out error))
			{
				_logger.LogWarning("  [KHONG DOC DUOC] {BaseDir}: {Error}", baseDir, error);
			}
			else
			{
				_logger.LogInformation("  [OK] {BaseDir} — {Count} muc con, vi du: {Sample}", baseDir, entries.Count, string.Join(", ", entries.Take(5)));
			}
		}
	}

	private List<string> SafeList(string dirPath, Func<List<string>> listEntries)
	{
		try
		{
			return listEntries();
		}
		catch (DirectoryNotFoundException)
		{
			return new List<string>();
		}
		catch (Exception ex2) when (ex2 is IOException || ex2 is UnauthorizedAccessException)
		{
			_logger.LogWarning("Khong doc duoc thu muc {DirPath}: {Message}", dirPath, ex2.Message);
			return new List<string>();
		}
	}
}
