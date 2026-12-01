namespace VNET_AT_Backend.Models.Others;

public class WiFiAP
{
	public string Name { get; set; } = string.Empty;


	public string MacAddress { get; set; } = string.Empty;


	public int SignalStrength { get; set; }

	public WiFiAP()
	{
	}

	public WiFiAP(string name, string macAddress, int signalStrength)
	{
		Name = name;
		MacAddress = macAddress;
		SignalStrength = signalStrength;
	}

	public override string ToString()
	{
		return $"{Name}|{MacAddress}|{SignalStrength}dBm";
	}
}
