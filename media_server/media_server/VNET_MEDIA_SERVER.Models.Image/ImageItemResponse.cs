namespace VNET_MEDIA_SERVER.Models.Image;

public class ImageItemResponse
{
	public int id { get; set; }

	public string filename { get; set; } = string.Empty;


	public string timestamp { get; set; } = string.Empty;


	public long time_stamp_utc { get; set; }

	public long update_time_utc { get; set; }

	public double? latitude { get; set; }

	public double? longitude { get; set; }

	public int? speed { get; set; }

	public string camera_name { get; set; } = string.Empty;


	public string? driver_name { get; set; }

	public string? driver_license { get; set; }

	public string image_url { get; set; } = string.Empty;

}
