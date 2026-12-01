using System;
using System.Linq;

namespace VNET_MEDIA_SERVER.Utils;

public static class ChannelName
{
	private const char FILTER_SEPARATOR = ',';

	public static int ExtractCameraId(string channel)
	{
		if (!TryExtractCameraId(channel, out var cameraId))
		{
			return 0;
		}
		return cameraId;
	}

	public static bool Matches(string channel, string filter)
	{
		if (string.IsNullOrWhiteSpace(filter))
		{
			return true;
		}
		if (filter.IndexOf(',') < 0)
		{
			return MatchesOne(channel, filter.Trim());
		}
		bool hasToken = false;
		string[] array = filter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach (string token in array)
		{
			hasToken = true;
			if (MatchesOne(channel, token))
			{
				return true;
			}
		}
		return !hasToken;
	}

	private static bool MatchesOne(string channel, string wanted)
	{
		if (channel == wanted)
		{
			return true;
		}
		if (TryExtractCameraId(wanted, out var wantedId) && TryExtractCameraId(channel, out var cameraId))
		{
			return cameraId == wantedId;
		}
		return false;
	}

	private static bool TryExtractCameraId(string channel, out int cameraId)
	{
		string digits = new string(channel.Where(char.IsAsciiDigit).ToArray());
		return int.TryParse(digits, out cameraId);
	}
}
