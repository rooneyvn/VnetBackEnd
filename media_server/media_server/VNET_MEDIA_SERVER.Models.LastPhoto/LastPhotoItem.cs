using System.Text.Json.Serialization;

namespace VNET_MEDIA_SERVER.Models.LastPhoto;

public class LastPhotoItem
{
	[JsonPropertyName("Id")]
	public long id { get; set; }

	[JsonPropertyName("UserId")]
	public int user_id { get; set; }

	[JsonPropertyName("DeviceId")]
	public int device_id { get; set; }

	[JsonPropertyName("CameraId")]
	public int camera_id { get; set; }

	[JsonPropertyName("TimestampUtc")]
	public long timestamp_utc { get; set; }

	[JsonPropertyName("Latitude")]
	public double latitude { get; set; }

	[JsonPropertyName("Longitude")]
	public double longitude { get; set; }

	[JsonPropertyName("Address")]
	public string address { get; set; } = string.Empty;


	[JsonPropertyName("ImageUrl")]
	public string image_url { get; set; } = string.Empty;


	[JsonPropertyName("CameraName")]
	public string camera_name { get; set; } = string.Empty;


	[JsonPropertyName("DeviceImei")]
	public string device_imei { get; set; } = string.Empty;


	[JsonPropertyName("DeviceName")]
	public string device_name { get; set; } = string.Empty;


	[JsonPropertyName("DriverName")]
	public string driver_name { get; set; } = string.Empty;


	[JsonPropertyName("DriverLicense")]
	public string driver_license { get; set; } = string.Empty;


	[JsonPropertyName("Speed")]
	public double speed { get; set; }
}
