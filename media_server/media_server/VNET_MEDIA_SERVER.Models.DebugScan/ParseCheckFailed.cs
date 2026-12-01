namespace VNET_MEDIA_SERVER.Models.DebugScan;

public class ParseCheckFailed
{
	public string filename { get; set; } = string.Empty;


	public string format { get; set; } = string.Empty;


	public bool parsed { get; set; }

	public string reason { get; set; } = string.Empty;

}
