using System;

namespace VNET_MEDIA_SERVER.Utils;

public static class TimestampParser
{
	private const int NEW_TIMESTAMP_LENGTH = 14;

	private const int OLD_TIMESTAMP_LENGTH = 13;

	private const int OLD_DATE_LENGTH = 6;

	private const int OLD_TIME_START_INDEX = 7;

	private const int TWO_DIGIT_YEAR_PIVOT = 69;

	private const string CENTURY_20 = "20";

	private const string CENTURY_19 = "19";

	public static bool TryParseNew(string value, out DateTime timestamp, out string sortKey)
	{
		timestamp = DateTime.MinValue;
		sortKey = string.Empty;
		if (value.Length != 14 || !IsAllDigits(value))
		{
			return false;
		}
		sortKey = value;
		return TryCreate(value, out timestamp);
	}

	public static bool TryParseOld(string value, out DateTime timestamp, out string sortKey)
	{
		timestamp = DateTime.MinValue;
		sortKey = string.Empty;
		if (value.Length != 13 || value[6] != '-')
		{
			return false;
		}
		string datePart = value.Substring(0, 6);
		string timePart = value.Substring(7);
		if (!IsAllDigits(datePart) || !IsAllDigits(timePart))
		{
			return false;
		}
		int twoDigitYear = ReadNumber(datePart, 0, 2);
		string century = ((twoDigitYear < 69) ? "20" : "19");
		sortKey = century + datePart + timePart;
		return TryCreate(sortKey, out timestamp);
	}

	private static bool TryCreate(string digits, out DateTime timestamp)
	{
		timestamp = DateTime.MinValue;
		int year = ReadNumber(digits, 0, 4);
		int month = ReadNumber(digits, 4, 2);
		int day = ReadNumber(digits, 6, 2);
		int hour = ReadNumber(digits, 8, 2);
		int minute = ReadNumber(digits, 10, 2);
		int second = ReadNumber(digits, 12, 2);
		if (year < 1 || month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(Math.Max(year, 1), Math.Clamp(month, 1, 12)) || hour > 23 || minute > 59 || second > 59)
		{
			return false;
		}
		timestamp = new DateTime(year, month, day, hour, minute, second, DateTimeKind.Unspecified);
		return true;
	}

	private static int ReadNumber(string digits, int start, int length)
	{
		int result = 0;
		for (int i = start; i < start + length; i++)
		{
			result = result * 10 + (digits[i] - 48);
		}
		return result;
	}

	private static bool IsAllDigits(string value)
	{
		foreach (char c in value)
		{
			if (c < '0' || c > '9')
			{
				return false;
			}
		}
		return true;
	}
}
