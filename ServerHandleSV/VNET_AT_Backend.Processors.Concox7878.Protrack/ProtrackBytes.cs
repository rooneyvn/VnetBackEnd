using System;
using System.Globalization;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackBytes
{
	private const int TERMINAL_ID_BYTE_LENGTH = 8;

	private const int DATE_TIME_BYTE_LENGTH = 6;

	private const int IMEI_DIGIT_LENGTH = 15;

	private const int CENTURY_BASE_YEAR = 2000;

	public static ushort ReadUInt16BE(byte[] data, int offset)
	{
		return (ushort)((data[offset] << 8) | data[offset + 1]);
	}

	public static uint ReadUInt24BE(byte[] data, int offset)
	{
		return (uint)((data[offset] << 16) | (data[offset + 1] << 8) | data[offset + 2]);
	}

	public static uint ReadUInt32BE(byte[] data, int offset)
	{
		return (uint)((data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3]);
	}

	public static DateTime? ParseDateTimeUtc(byte[] data, int offset)
	{
		if (offset + 6 > data.Length)
		{
			return null;
		}
		int year = 2000 + data[offset];
		int month = data[offset + 1];
		int day = data[offset + 2];
		int hour = data[offset + 3];
		int minute = data[offset + 4];
		int second = data[offset + 5];
		if (month < 1 || month > 12 || day < 1 || day > 31)
		{
			return null;
		}
		if (hour > 23 || minute > 59 || second > 59)
		{
			return null;
		}
		if (day > DateTime.DaysInMonth(year, month))
		{
			return null;
		}
		return new DateTime(year, month, day, hour, minute, second, DateTimeKind.Utc);
	}

	public static string DecodeTerminalId(byte[] data, int offset)
	{
		if (offset + 8 > data.Length)
		{
			return string.Empty;
		}
		string packed = Convert.ToHexString(data, offset, 8);
		if (packed.Length > 15 && packed.StartsWith('0'))
		{
			return packed.Substring(1);
		}
		return packed;
	}

	public static string FormatMacAddress(byte[] data, int offset)
	{
		string[] parts = new string[6];
		for (int i = 0; i < 6; i++)
		{
			parts[i] = data[offset + i].ToString("X2", CultureInfo.InvariantCulture);
		}
		return string.Join(":", parts);
	}

	public static string ToHex(byte[] data, int offset, int count)
	{
		return Convert.ToHexString(data, offset, count);
	}
}
