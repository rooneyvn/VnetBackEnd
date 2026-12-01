namespace VNET_AT_Backend.Models.Monitoring;

public class TcpConnectionIdleBuckets
{
	public long under_1_minute { get; set; }

	public long from_1_to_5_minutes { get; set; }

	public long from_5_to_30_minutes { get; set; }

	public long over_30_minutes { get; set; }
}
