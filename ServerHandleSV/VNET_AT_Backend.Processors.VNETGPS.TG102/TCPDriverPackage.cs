using System;
using System.Text;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPDriverPackage : TG102Package
{
	public byte order_of_driver { get; set; }

	public string driver_tag { get; set; }

	public byte number_of_over_4h { get; set; }

	public ushort continuous_driving_time { get; set; }

	public ushort inday_driving_time { get; set; }

	public string driver_license { get; set; }

	public string driver_name { get; set; }

	public TCPDriverPackage(byte[] data)
		: base(data)
	{
		order_of_driver = data[12];
		driver_tag = Convert.ToHexString(data, 13, 8);
		order_of_driver = data[21];
		continuous_driving_time = BitConverter.ToUInt16(data, 22);
		inday_driving_time = BitConverter.ToUInt16(data, 24);
		if (base.length_of_content > 14)
		{
			driver_license = Encoding.UTF8.GetString(data, 26, 16);
			driver_name = Encoding.UTF8.GetString(data, 42, 24);
		}
	}
}
