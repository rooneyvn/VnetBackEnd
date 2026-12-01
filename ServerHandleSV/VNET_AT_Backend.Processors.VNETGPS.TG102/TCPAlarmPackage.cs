using System;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPAlarmPackage : TG102Package
{
	public ushort code { get; set; }

	public ushort value { get; set; }

	public ushort reserved0 { get; set; }

	public ushort reserved1 { get; set; }

	public TCPAlarmPackage(byte[] data)
		: base(data)
	{
		code = BitConverter.ToUInt16(data, 12);
		value = BitConverter.ToUInt16(data, 14);
		reserved0 = BitConverter.ToUInt16(data, 16);
		reserved1 = BitConverter.ToUInt16(data, 18);
	}
}
