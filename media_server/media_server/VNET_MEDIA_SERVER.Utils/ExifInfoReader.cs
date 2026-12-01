using System;
using System.Collections.Generic;
using System.Linq;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Jpeg;
using Microsoft.Extensions.Logging;
using VNET_MEDIA_SERVER.Models;

namespace VNET_MEDIA_SERVER.Utils;

public class ExifInfoReader
{
	private static readonly IJpegSegmentMetadataReader[] EXIF_ONLY_READERS = new IJpegSegmentMetadataReader[1]
	{
		new ExifReader()
	};

	private readonly ILogger<ExifInfoReader> _logger;

	public ExifInfoReader(ILogger<ExifInfoReader> logger)
	{
		_logger = logger;
	}

	public ImageInfo Resolve(ParsedImageName parsed, string filePath)
	{
		if (!parsed.is_old_format)
		{
			return new ImageInfo
			{
				latitude = parsed.latitude,
				longitude = parsed.longitude,
				driver_name = parsed.driver_name,
				driver_license = parsed.driver_license
			};
		}
		return ReadExif(filePath);
	}

	private ImageInfo ReadExif(string filePath)
	{
		try
		{
			IReadOnlyList<Directory> directories = JpegMetadataReader.ReadMetadata(filePath, EXIF_ONLY_READERS);
			return BuildInfo(directories);
		}
		catch (Exception ex)
		{
			_logger.LogDebug("Khong doc duoc EXIF {FilePath}: {Message}", filePath, ex.Message);
			return new ImageInfo();
		}
	}

	private static ImageInfo BuildInfo(IReadOnlyList<Directory> directories)
	{
		ImageInfo info = new ImageInfo();
		GpsDirectory gps = directories.OfType<GpsDirectory>().FirstOrDefault();
		if (gps != null)
		{
			info.latitude = ExifValueParser.ToDecimalDegrees(gps.GetRationalArray(2), gps.GetString(1));
			info.longitude = ExifValueParser.ToDecimalDegrees(gps.GetRationalArray(4), gps.GetString(3));
		}
		string description = directories.OfType<ExifIfd0Directory>().FirstOrDefault()?.GetString(270);
		(info.driver_name, info.driver_license) = ExifValueParser.ParseDriverInfo(description);
		return info;
	}
}
