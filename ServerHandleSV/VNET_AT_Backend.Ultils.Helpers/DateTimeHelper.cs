using System;
using System.Collections.Generic;
using System.Globalization;

namespace VNET_AT_Backend.Ultils.Helpers;

public class DateTimeHelper
{
	private static readonly DateTime UnixEpochTicks = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	public static long GetUnixTimestampTicks(DateTime datetime)
	{
		return (long)(TimeZoneInfo.ConvertTimeToUtc(datetime) - UnixEpochTicks).TotalSeconds;
	}

	public static long GetTimestampTicks(DateTime datetime)
	{
		return (long)(datetime - UnixEpochTicks).TotalSeconds;
	}

	public static string GetYearMonthFromDate(DateTime dt)
	{
		return dt.ToString("yyyyMM");
	}

	public static DateTime UnixTimeStampToDateTime(double unixTimeStamp)
	{
		return new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc).AddSeconds(unixTimeStamp).ToUniversalTime();
	}

	public static DateTime? TryParseFromStringFormats(string input, List<string> formats)
	{
		if (string.IsNullOrEmpty(input) || formats == null || formats.Count == 0)
		{
			return null;
		}
		foreach (string format in formats)
		{
			if (DateTime.TryParseExact(input, format, null, DateTimeStyles.None, out var result))
			{
				return result;
			}
		}
		return null;
	}
}
