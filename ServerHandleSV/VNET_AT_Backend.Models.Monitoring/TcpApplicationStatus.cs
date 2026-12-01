using System.Collections.Generic;

namespace VNET_AT_Backend.Models.Monitoring;

public class TcpApplicationStatus : TcpConnectionGroupStatus
{
	public long snapshot_at_utc { get; set; }

	public long snapshot_duration_ms { get; set; }

	public long peak_connections_since_start { get; set; }

	public long opened_total_since_start { get; set; }

	public long closed_total_since_start { get; set; }

	public long received_bytes_total_since_start { get; set; }

	public long receive_callbacks_total_since_start { get; set; }

	public long unique_remote_ips { get; set; }

	public long max_connections_per_remote_ip { get; set; }

	public double inactive_percent { get; set; }

	public double no_data_percent { get; set; }

	public double unknown_or_unidentified_percent { get; set; }

	public double connections_per_unique_known_device { get; set; }

	public TcpConnectionRateStatus rates_last_minute { get; set; } = new TcpConnectionRateStatus();


	public TcpConnectionAgeBuckets age_buckets { get; set; } = new TcpConnectionAgeBuckets();


	public TcpConnectionIdleBuckets idle_buckets { get; set; } = new TcpConnectionIdleBuckets();


	public TcpIdleCleanupStatus idle_cleanup { get; set; } = new TcpIdleCleanupStatus();


	public Dictionary<string, TcpConnectionGroupStatus> by_processor { get; set; } = new Dictionary<string, TcpConnectionGroupStatus>();


	public List<TcpRemotePrefixStatus> top_remote_prefixes { get; set; } = new List<TcpRemotePrefixStatus>();

}
