using System;
using System.Globalization;

namespace VNET_MEDIA_SERVER.Models;

public class ParsedImageName
{
	public string channel { get; set; } = string.Empty;


	public DateTime timestamp { get; set; } = DateTime.MinValue;


	public double? latitude { get; set; }

	public double? longitude { get; set; }

	public int? speed { get; set; }

	public string? driver_name { get; set; }

	public string? driver_license { get; set; }

	public bool is_old_format { get; set; }

	public string date_dir => timestamp.ToString("yy-MM-dd", CultureInfo.InvariantCulture);

	public string timestamp_text => timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
