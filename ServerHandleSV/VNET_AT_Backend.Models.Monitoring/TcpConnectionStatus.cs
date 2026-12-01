using System.Collections.Generic;

namespace VNET_AT_Backend.Models.Monitoring;

public class TcpConnectionStatus
{
	public TcpConnectionThresholds thresholds { get; set; } = new TcpConnectionThresholds();


	public TcpApplicationStatus application { get; set; } = new TcpApplicationStatus();


	public TcpOperatingSystemStatus operating_system { get; set; } = new TcpOperatingSystemStatus();


	public Dictionary<string, TcpListenerStatus> listeners { get; set; } = new Dictionary<string, TcpListenerStatus>();

}
