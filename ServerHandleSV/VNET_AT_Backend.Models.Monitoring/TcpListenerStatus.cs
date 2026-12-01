namespace VNET_AT_Backend.Models.Monitoring;

public class TcpListenerStatus
{
	public int port { get; set; }

	public bool listening { get; set; }
}
