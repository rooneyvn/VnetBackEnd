using System;
using System.Text;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPLoginPackage : TG102Package
{
	public string id_of_device { get; set; }

	public string firmware_version { get; set; }

	public ushort code { get; set; }

	public byte status { get; set; }

	public byte device_family { get; set; }

	public TCPLoginPackage(byte[] data)
		: base(data)
	{
		id_of_device = Convert.ToHexString(data, 12, 8).Substring(0, 15);
		firmware_version = Encoding.UTF8.GetString(data, 20, 8);
		code = BitConverter.ToUInt16(data, 28);
		status = data[30];
		device_family = data[31];
	}
}
