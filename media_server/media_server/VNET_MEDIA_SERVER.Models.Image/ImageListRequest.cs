namespace VNET_MEDIA_SERVER.Models.Image;

public class ImageListRequest
{
	public string? imei { get; set; }

	public string? from { get; set; }

	public string? to { get; set; }

	public string? prefix { get; set; }

	public string? page_size { get; set; }

	public string? page_no { get; set; }

	public string? order_by { get; set; }
}
