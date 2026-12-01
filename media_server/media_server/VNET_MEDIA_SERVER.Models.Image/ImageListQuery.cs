using System;

namespace VNET_MEDIA_SERVER.Models.Image;

public class ImageListQuery
{
	public string imei { get; set; } = string.Empty;


	public string channel { get; set; } = string.Empty;


	public DateTime time_from { get; set; } = DateTime.MinValue;


	public DateTime time_to { get; set; } = DateTime.MinValue;


	public int? page_size { get; set; }

	public int page_no { get; set; } = 1;


	public bool is_descending { get; set; }
}
