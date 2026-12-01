namespace VNET_MEDIA_SERVER.Models.DebugScan;

public class ParseCheckSucceeded
{
	public string filename { get; set; } = string.Empty;


	public string format { get; set; } = string.Empty;


	public bool parsed { get; set; } = true;


	public string channel { get; set; } = string.Empty;


	public string timestamp { get; set; } = string.Empty;


	public string date_dir_mong_doi { get; set; } = string.Empty;


	public double? latitude { get; set; }

	public double? longitude { get; set; }

	public int? speed { get; set; }

	public string? driver_name { get; set; }

	public string? driver_license { get; set; }
}
