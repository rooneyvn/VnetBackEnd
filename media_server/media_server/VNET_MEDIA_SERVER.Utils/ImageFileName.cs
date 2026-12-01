using System;
using System.Globalization;
using System.IO;
using VNET_MEDIA_SERVER.Models;

namespace VNET_MEDIA_SERVER.Utils;

public static class ImageFileName
{
	private const char PART_SEPARATOR = '_';

	private const char HIDDEN_FILE_PREFIX = '.';

	private const int OLD_TIMESTAMP_LENGTH = 13;

	private const int OLD_TIMESTAMP_SEPARATOR_INDEX = 6;

	private const int OLD_FORMAT_MIN_PARTS = 2;

	private const int NEW_FORMAT_MIN_PARTS = 6;

	private const int DRIVER_LICENSE_PART_INDEX = 6;

	private const string NONE_VALUE = "None";

	public static bool IsImageFile(string fileName)
	{
		if (fileName.Length == 0 || fileName[0] == '.')
		{
			return false;
		}
		string[] iMAGE_EXTENSIONS = MediaConstants.IMAGE_EXTENSIONS;
		foreach (string extension in iMAGE_EXTENSIONS)
		{
			if (fileName.EndsWith(extension, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsOldFormat(string fileName)
	{
		return IsOldFormatParts(SplitParts(fileName));
	}

	public static bool TryGetSortKey(string fileName, string channelFilter, out string channel, out string sortKey)
	{
		channel = string.Empty;
		sortKey = string.Empty;
		string[] parts = SplitParts(fileName);
		if (!IsChannelAccepted(parts, channelFilter))
		{
			return false;
		}
		channel = parts[0];
		DateTime timestamp;
		if (IsOldFormatParts(parts))
		{
			return TimestampParser.TryParseOld(parts[1], out timestamp, out sortKey);
		}
		if (parts.Length >= 6)
		{
			return TimestampParser.TryParseNew(parts[1], out timestamp, out sortKey);
		}
		return false;
	}

	public static ParsedImageName? Parse(string fileName, string channelFilter = "")
	{
		string[] parts = SplitParts(fileName);
		if (!IsChannelAccepted(parts, channelFilter))
		{
			return null;
		}
		if (!IsOldFormatParts(parts))
		{
			return ParseNew(parts);
		}
		return ParseOld(parts);
	}

	private static ParsedImageName? ParseOld(string[] parts)
	{
		if (!TimestampParser.TryParseOld(parts[1], out DateTime timestamp, out string _))
		{
			return null;
		}
		return new ParsedImageName
		{
			channel = parts[0],
			timestamp = timestamp,
			is_old_format = true
		};
	}

	private static ParsedImageName? ParseNew(string[] parts)
	{
		if (parts.Length < 6 || !TimestampParser.TryParseNew(parts[1], out DateTime timestamp, out string _))
		{
			return null;
		}
		string driverLicense = ((parts.Length > 6) ? parts[6] : null);
		return new ParsedImageName
		{
			channel = parts[0],
			timestamp = timestamp,
			latitude = TryParseDouble(NoneToNull(parts[2])),
			longitude = TryParseDouble(NoneToNull(parts[3])),
			speed = TryParseInt(NoneToNull(parts[4])),
			driver_name = NoneToNull(parts[5])?.Replace('-', ' '),
			driver_license = NoneToNull(driverLicense)
		};
	}

	private static string[] SplitParts(string fileName)
	{
		return Path.GetFileNameWithoutExtension(fileName).Split('_');
	}

	private static bool IsChannelAccepted(string[] parts, string channelFilter)
	{
		if (parts.Length < 2)
		{
			return false;
		}
		return ChannelName.Matches(parts[0], channelFilter);
	}

	private static bool IsOldFormatParts(string[] parts)
	{
		if (parts.Length < 2)
		{
			return false;
		}
		string timePart = parts[1];
		if (timePart.Length == 13)
		{
			return timePart[6] == '-';
		}
		return false;
	}

	private static string? NoneToNull(string? value)
	{
		if (value == null)
		{
			return null;
		}
		value = value.Trim();
		if (value.Length != 0 && !(value == "None"))
		{
			return value;
		}
		return null;
	}

	private static double? TryParseDouble(string? value)
	{
		if (value != null && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && double.IsFinite(result))
		{
			return result;
		}
		return null;
	}

	private static int? TryParseInt(string? value)
	{
		if (value != null && int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return null;
	}
}
