namespace VNET_AT_Backend.Processors.Aithings;

public class AIthingsGPSPackage : AithingsPackage
{
	public double lat { get; set; }

	public double lon { get; set; }

	public int speed { get; set; }

	public int satellite { get; set; }

	public int heading { get; set; }

	public AithingAddInfo addinfo { get; set; } = new AithingAddInfo();

}
