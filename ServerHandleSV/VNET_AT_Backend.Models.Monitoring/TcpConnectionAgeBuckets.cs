namespace VNET_AT_Backend.Models.Monitoring;

public class TcpConnectionAgeBuckets
{
	public long under_10_seconds { get; set; }

	public long from_10_to_60_seconds { get; set; }

	public long from_1_to_5_minutes { get; set; }

	public long from_5_to_30_minutes { get; set; }

	public long over_30_minutes { get; set; }
}
