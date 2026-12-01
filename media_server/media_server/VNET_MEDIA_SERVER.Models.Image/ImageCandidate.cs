namespace VNET_MEDIA_SERVER.Models.Image;

public class ImageCandidate
{
	public string file_path { get; set; } = string.Empty;


	public string file_name { get; set; } = string.Empty;


	public ParsedImageName parsed { get; set; } = new ParsedImageName();


	public int id { get; set; }
}
