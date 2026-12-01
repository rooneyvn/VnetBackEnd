namespace VNET_MEDIA_SERVER.Models;

public class LatestImageEntry
{
	public string file_path { get; set; } = string.Empty;


	public string file_name { get; set; } = string.Empty;


	public string channel { get; set; } = string.Empty;


	public string sort_key { get; set; } = string.Empty;


	public ImageInfo? cached_info { get; set; }

	public bool IsNewerThan(LatestImageEntry? other)
	{
		if (other == null)
		{
			return true;
		}
		int compare = string.CompareOrdinal(sort_key, other.sort_key);
		if (compare <= 0)
		{
			if (compare == 0)
			{
				return string.CompareOrdinal(file_name, other.file_name) > 0;
			}
			return false;
		}
		return true;
	}
}
