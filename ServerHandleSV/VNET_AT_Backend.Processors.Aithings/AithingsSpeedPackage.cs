namespace VNET_AT_Backend.Processors.Aithings;

public class AithingsSpeedPackage : AithingsPackage
{
	public int speed { get; set; }

	public int heading { get; set; }

	public string history { get; set; } = string.Empty;

}
