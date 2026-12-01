using System.Collections.Generic;

namespace VNET_AT_Backend.Models.Monitoring;

public class TcpOperatingSystemStatus
{
	public long sampled_at_utc { get; set; }

	public long sample_age_seconds { get; set; }

	public long sample_duration_ms { get; set; }

	public string sample_error { get; set; } = string.Empty;


	public TcpStateStatus all_listeners { get; set; } = new TcpStateStatus();


	public Dictionary<string, TcpStateStatus> by_listener { get; set; } = new Dictionary<string, TcpStateStatus>();

}
