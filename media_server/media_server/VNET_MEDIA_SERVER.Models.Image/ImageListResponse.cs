using System.Collections.Generic;

namespace VNET_MEDIA_SERVER.Models.Image;

public class ImageListResponse
{
	public List<ImageItemResponse> images { get; set; } = new List<ImageItemResponse>();


	public int count { get; set; }

	public int? page_size { get; set; }

	public int page_no { get; set; } = 1;


	public int total_pages { get; set; }
}
