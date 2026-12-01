namespace VNET_MEDIA_SERVER.Models.Video;

public class VideoStatusResponse
{
	public string imei { get; set; } = string.Empty;


	public string filename { get; set; } = string.Empty;


	public string status { get; set; } = "not_found";


	public long size { get; set; }

	public string? last_modified { get; set; }
}
