using System;
using System.Linq;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPImagePackage : TG102Package
{
	public byte camera_id { get; set; }

	public byte package_serial_number { get; set; }

	public ushort number_of_package { get; set; }

	public uint size_of_image { get; set; }

	public byte[] image_data { get; set; }

	public TCPImagePackage(byte[] data)
		: base(data)
	{
		camera_id = data[12];
		package_serial_number = data[13];
		number_of_package = BitConverter.ToUInt16(data, 14);
		size_of_image = BitConverter.ToUInt32(data, 16);
		image_data = data.Skip(20).Take(1024).ToArray();
	}
}
