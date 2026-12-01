using System.Collections.Generic;

namespace VNET_AT_Backend.Main;

public sealed class TcpIdleScanResult
{
	public List<TcpIdleCandidate> candidates { get; } = new List<TcpIdleCandidate>();


	public long scanned_count { get; set; }

	public long idle_count { get; set; }
}
