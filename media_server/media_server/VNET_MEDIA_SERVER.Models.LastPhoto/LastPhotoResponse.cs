using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VNET_MEDIA_SERVER.Models.LastPhoto;

public class LastPhotoResponse
{
	[JsonPropertyName("Status")]
	public int status { get; set; } = 200;


	[JsonPropertyName("Message")]
	public string message { get; set; } = "OK";


	[JsonPropertyName("Data")]
	public List<LastPhotoItem> data { get; set; } = new List<LastPhotoItem>();

}
