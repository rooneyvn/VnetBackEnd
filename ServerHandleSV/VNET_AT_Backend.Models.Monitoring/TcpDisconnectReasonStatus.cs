namespace VNET_AT_Backend.Models.Monitoring;

public class TcpDisconnectReasonStatus
{
	public long remote_closed { get; set; }

	public long socket_error { get; set; }

	public long invalid_protocol { get; set; }

	public long processing_error { get; set; }

	public long server_shutdown { get; set; }

	public long idle_timeout { get; set; }

	public long other { get; set; }
}
