namespace VNET_AT_Backend.Models.Monitoring;

public class TcpRemotePrefixStatus
{
	public string remote_prefix { get; set; } = string.Empty;


	public long current_connections { get; set; }

	public long inactive_connections { get; set; }

	public long no_data_connections { get; set; }

	public long unidentified_connections { get; set; }
}
