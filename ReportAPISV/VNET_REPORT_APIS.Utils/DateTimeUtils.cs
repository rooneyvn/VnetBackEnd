using System;

namespace VNET_REPORT_APIS.Utils;

public class DateTimeUtils
{
	public static string SecondsToStringHHMMSS(long seconds)
	{
		string prefix = "";
		if (seconds < 0)
		{
			prefix = "-";
			seconds = -seconds;
		}
		TimeSpan time = TimeSpan.FromSeconds(seconds);
		string formatted = $"{(int)time.TotalHours:D2}:{time.Minutes:D2}:{time.Seconds:D2}";
		return prefix + formatted;
	}

	public static string FormatTimeSpan(TimeSpan ts)
	{
		return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
	}
}
