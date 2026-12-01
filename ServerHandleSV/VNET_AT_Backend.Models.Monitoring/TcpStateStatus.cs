namespace VNET_AT_Backend.Models.Monitoring;

public class TcpStateStatus
{
	public long total { get; set; }

	public long established { get; set; }

	public long syn_received { get; set; }

	public long time_wait { get; set; }

	public long close_wait { get; set; }

	public long fin_wait_1 { get; set; }

	public long fin_wait_2 { get; set; }

	public long last_ack { get; set; }

	public long closing { get; set; }

	public long other { get; set; }
}
