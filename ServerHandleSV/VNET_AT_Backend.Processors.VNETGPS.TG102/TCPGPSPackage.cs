using System;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPGPSPackage : TG102Package
{
	public double latitude { get; set; }

	public double longitude { get; set; }

	public byte locating_infomation { get; set; }

	public byte number_of_satellite { get; set; }

	public byte speed { get; set; }

	public uint distance { get; set; }

	public ushort heading { get; set; }

	public byte dhop { get; set; }

	public TCPGPSPackage(byte[] data)
		: base(data)
	{
		latitude = MF.HexStringToLatitude(Convert.ToHexString(data, 12, 4));
		longitude = MF.HexStringToLongitude(Convert.ToHexString(data, 16, 5));
		locating_infomation = data[21];
		number_of_satellite = data[22];
		speed = data[23];
		distance = BitConverter.ToUInt32(data, 24);
		heading = (ushort)(data[28] * 2);
		dhop = data[29];
	}
}
