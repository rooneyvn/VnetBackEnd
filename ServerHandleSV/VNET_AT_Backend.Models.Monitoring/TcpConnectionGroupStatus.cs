namespace VNET_AT_Backend.Models.Monitoring;

public class TcpConnectionGroupStatus
{
	public long current_connections { get; set; }

	public long active_connections { get; set; }

	public long inactive_connections { get; set; }

	public long no_data_connections { get; set; }

	public long identified_connections { get; set; }

	public long known_device_connections { get; set; }

	public long unknown_device_connections { get; set; }

	public long unidentified_connections { get; set; }

	public long unique_known_devices { get; set; }

	public long duplicate_device_connections { get; set; }

	public long received_bytes_current_connections { get; set; }

	public long last_activity_at_utc { get; set; }

	public long max_idle_seconds { get; set; }
}
