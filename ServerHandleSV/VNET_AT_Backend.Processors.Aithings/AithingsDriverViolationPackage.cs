namespace VNET_AT_Backend.Processors.Aithings;

public class AithingsDriverViolationPackage : AithingsPackage
{
	public int speed { get; set; }

	public string driver_license { get; set; } = string.Empty;


	public string vehicle_plate { get; set; } = string.Empty;


	public string driver_name { get; set; } = string.Empty;


	public double lat { get; set; }

	public double lon { get; set; }

	public string behavior { get; set; } = string.Empty;

}
