namespace VNET_AT_Backend.Models.Monitoring;

public class TcpConnectionRateStatus
{
	public double accepted_per_sec { get; set; }

	public long accepted_peak_per_sec { get; set; }

	public double disconnected_per_sec { get; set; }

	public long disconnected_peak_per_sec { get; set; }

	public double received_bytes_per_sec { get; set; }

	public double receive_callbacks_per_sec { get; set; }

	public double short_lived_disconnected_per_sec { get; set; }

	public double closed_before_first_data_per_sec { get; set; }

	public double invalid_protocol_per_sec { get; set; }

	public TcpDisconnectReasonStatus disconnect_reasons_last_minute { get; set; } = new TcpDisconnectReasonStatus();

}
