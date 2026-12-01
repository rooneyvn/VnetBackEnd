namespace VNET_AT_Backend.TransferModule.C08;

public class C08TopicStatSnapshot
{
	public long? last_sent_at_utc { get; set; }

	public string? last_sent_at { get; set; }

	public int last_sent_total { get; set; }

	public int last_sent_success { get; set; }

	public int last_sent_failed { get; set; }

	public int mpm_total { get; set; }

	public int mpm_success { get; set; }

	public int mpm_failed { get; set; }
}
