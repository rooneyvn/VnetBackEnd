namespace VNET_AT_Backend.TransferModule.C08;

public class C08ResendRequest
{
	public long device_id { get; set; }

	public string from { get; set; } = string.Empty;


	public string to { get; set; } = string.Empty;


	public int prev_sent_timestamp_utc { get; set; }
}
