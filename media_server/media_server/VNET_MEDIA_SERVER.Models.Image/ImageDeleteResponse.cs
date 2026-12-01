namespace VNET_MEDIA_SERVER.Models.Image;

public class ImageDeleteResponse
{
	public string imei { get; set; } = string.Empty;


	public string filename { get; set; } = string.Empty;


	public int deleted_count { get; set; }
}
