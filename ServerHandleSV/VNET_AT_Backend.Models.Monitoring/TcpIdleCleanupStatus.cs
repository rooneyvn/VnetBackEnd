namespace VNET_AT_Backend.Models.Monitoring;

public class TcpIdleCleanupStatus
{
	public bool enabled { get; set; }

	public int idle_timeout_seconds { get; set; }

	public int max_reap_per_run { get; set; }

	public long reaped_total_since_start { get; set; }

	public long reaped_last_run { get; set; }

	public long scanned_last_run { get; set; }

	public long idle_found_last_run { get; set; }

	public long last_run_at_utc { get; set; }

	public long last_run_duration_ms { get; set; }

	public bool capped_last_run { get; set; }
}
