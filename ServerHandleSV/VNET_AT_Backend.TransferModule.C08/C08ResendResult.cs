namespace VNET_AT_Backend.TransferModule.C08;

public class C08ResendResult
{
	public long device_id { get; set; }

	public string from { get; set; } = string.Empty;


	public string to { get; set; } = string.Empty;


	public int total_points { get; set; }

	public int skipped_invalid_location { get; set; }

	public int throttled { get; set; }

	public int sent_success { get; set; }

	public int sent_failed { get; set; }

	public int last_sent_timestamp_utc { get; set; }

	public long elapsed_ms { get; set; }
}
