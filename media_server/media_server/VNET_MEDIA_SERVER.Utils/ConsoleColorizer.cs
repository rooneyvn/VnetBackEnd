using System;

namespace VNET_MEDIA_SERVER.Utils;

public static class ConsoleColorizer
{
	public const string GREEN = "\u001b[32m";

	public const string RED = "\u001b[31m";

	public const string YELLOW = "\u001b[33m";

	public const string MAGENTA = "\u001b[35m";

	public const string CYAN = "\u001b[36m";

	public const string GRAY = "\u001b[1m\u001b[30m";

	private const string BOLD = "\u001b[1m";

	private const string RESET = "\u001b[39m\u001b[22m";

	public static bool enabled { get; set; } = !Console.IsOutputRedirected;


	public static string Paint(object value, string color, bool bold = false)
	{
		string text = value.ToString() ?? string.Empty;
		if (!enabled)
		{
			return text;
		}
		return (bold ? "\u001b[1m" : string.Empty) + color + text + "\u001b[39m\u001b[22m";
	}

	public static string PaintCount(long count, string color, bool bold = false)
	{
		if (count != 0L)
		{
			return Paint(count, color, bold);
		}
		return Paint(count, "\u001b[1m\u001b[30m");
	}

	public static string PaintStatusCode(int statusCode)
	{
		if (statusCode >= 500)
		{
			return Paint(statusCode, "\u001b[35m", bold: true);
		}
		if (statusCode >= 400)
		{
			return Paint(statusCode, "\u001b[31m");
		}
		return Paint(statusCode, "\u001b[32m");
	}
}
