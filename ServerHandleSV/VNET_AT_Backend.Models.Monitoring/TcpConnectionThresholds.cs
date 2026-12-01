namespace VNET_AT_Backend.Models.Monitoring;

public class TcpConnectionThresholds
{
	public int active_window_seconds { get; set; }

	public int short_lived_seconds { get; set; }

	public int idle_timeout_seconds { get; set; }

	public int application_sample_interval_seconds { get; set; }

	public int os_sample_interval_seconds { get; set; }
}
