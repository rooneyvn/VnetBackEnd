using System;
using MySqlConnector;

namespace VNET_AT_Backend.Ultils.Helpers;

public static class MySqlDataReaderExtensions
{
	public static bool IsDBNull(this MySqlDataReader reader, string column)
	{
		return reader.IsDBNull(reader.GetOrdinal(column));
	}

	public static string GetStringSafe(this MySqlDataReader reader, string column)
	{
		if (!reader.IsDBNull(column))
		{
			return reader.GetString(column);
		}
		return string.Empty;
	}

	public static int GetInt32Safe(this MySqlDataReader reader, string column)
	{
		if (!reader.IsDBNull(column))
		{
			return reader.GetInt32(column);
		}
		return 0;
	}

	public static long GetInt64Safe(this MySqlDataReader reader, string column)
	{
		if (!reader.IsDBNull(column))
		{
			return reader.GetInt64(column);
		}
		return 0L;
	}

	public static double GetDoubleSafe(this MySqlDataReader reader, string column)
	{
		if (!reader.IsDBNull(column))
		{
			return reader.GetDouble(column);
		}
		return 0.0;
	}

	public static DateTime GetDateTimeSafe(this MySqlDataReader reader, string column)
	{
		if (!reader.IsDBNull(column))
		{
			return reader.GetDateTime(column);
		}
		return DateTime.MinValue;
	}
}
