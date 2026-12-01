namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPSpeedPackage : TG102Package
{
	public byte half_of_course { get; set; }

	public byte instant_speed { get; set; }

	public byte[] historycal_speed { get; set; }

	public TCPSpeedPackage(byte[] data)
		: base(data)
	{
		half_of_course = data[12];
		instant_speed = data[13];
		historycal_speed = new byte[30];
		for (int i = 0; i < 30; i++)
		{
			historycal_speed[i] = data[14 + i];
		}
	}
}
