namespace VNET_AT_Backend.Processors.Aithings;

public class AithingsGeneralPackage : AithingsPackage
{
	public double power_voltage { get; set; }

	public double battery_voltage { get; set; }

	public int power_status { get; set; }

	public int gsm_signal { get; set; }

	public int uptime { get; set; }

	public int memory_status { get; set; }

	public int acc { get; set; }

	public int engine { get; set; }

	public int air { get; set; }

	public int door { get; set; }

	public int ben { get; set; }

	public AithingAddInfo addinfo { get; set; } = new AithingAddInfo();

}
