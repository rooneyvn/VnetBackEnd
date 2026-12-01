namespace VNET_AT_Backend.Connectors;

public class WiFiAccessPointRequest
{
	public string macAddress { get; set; } = string.Empty;


	public int signalStrength { get; set; }

	public int channel { get; set; }
}
