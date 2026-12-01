namespace VNET_AT_Backend.Processors.Aithings;

public class AithingAddInfo
{
	public bool valid { get; set; }

	public int acc { get; set; }

	public int signalStrength { get; set; }

	public int hdop { get; set; }

	public uint mileage { get; set; }

	public int numOfSatellites { get; set; }

	public string originalData { get; set; } = string.Empty;

}
