namespace VNET_AT_Backend.Connectors;

public class CellTowerRequest
{
	public int cellId { get; set; }

	public int locationAreaCode { get; set; }

	public int mobileCountryCode { get; set; }

	public int mobileNetworkCode { get; set; }

	public int signalStrength { get; set; }
}
