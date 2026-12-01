namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackCommandResponseData
{
	public uint server_flag { get; set; }

	public byte content_code { get; set; }

	public string content { get; set; } = string.Empty;

}
