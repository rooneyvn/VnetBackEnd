using System;
using System.Linq;
using System.Text.Json;
using MetadataExtractor;

namespace VNET_MEDIA_SERVER.Utils;

public static class ExifValueParser
{
	private const int DMS_COMPONENT_COUNT = 3;

	private const double MINUTES_PER_DEGREE = 60.0;

	private const double SECONDS_PER_DEGREE = 3600.0;

	private const int COORDINATE_DECIMALS = 8;

	private const string SOUTH_REF = "S";

	private const string WEST_REF = "W";

	private const string DRIVER_NAME_KEY = "driver_name";

	private const string DRIVER_CODE_KEY = "driver_code";

	public static double? ToDecimalDegrees(Rational[]? coordinate, string? reference)
	{
		if (coordinate == null || reference == null || coordinate.Length < 3)
		{
			return null;
		}
		if (coordinate.Take(3).Any((Rational part) => part.Denominator == 0))
		{
			return null;
		}
		double value = coordinate[0].ToDouble() + coordinate[1].ToDouble() / 60.0 + coordinate[2].ToDouble() / 3600.0;
		if (reference == "S" || reference == "W")
		{
			value = 0.0 - value;
		}
		return Math.Round(value, 8);
	}

	public static (string? driverName, string? driverLicense) ParseDriverInfo(string? description)
	{
		if (string.IsNullOrEmpty(description))
		{
			return (null, null);
		}
		try
		{
			using JsonDocument document = JsonDocument.Parse(description);
			if (document.RootElement.ValueKind != JsonValueKind.Object)
			{
				return (null, null);
			}
			return (ReadText(document.RootElement, "driver_name"), ReadText(document.RootElement, "driver_code"));
		}
		catch (JsonException)
		{
			return (null, null);
		}
	}

	private static string? ReadText(JsonElement root, string key)
	{
		if (!root.TryGetProperty(key, out var element))
		{
			return null;
		}
		string text2;
		switch (element.ValueKind)
		{
		case JsonValueKind.String:
			text2 = element.GetString() ?? string.Empty;
			break;
		case JsonValueKind.Number:
			text2 = ((element.GetDouble() == 0.0) ? string.Empty : element.GetRawText());
			break;
		case JsonValueKind.True:
			text2 = "True";
			break;
		case JsonValueKind.Object:
		case JsonValueKind.Array:
			text2 = element.GetRawText();
			break;
		default:
			text2 = string.Empty;
			break;
		}
		string text = text2;
		text = text.Trim();
		if (text.Length != 0)
		{
			return text;
		}
		return null;
	}
}
