using System;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPLbsPackage : TG102Package
{
	public ushort mcc { get; set; }

	public ushort lac { get; set; }

	public ushort cid { get; set; }

	public byte mnc { get; set; }

	public byte reserved { get; set; }

	public TCPLbsPackage(byte[] data)
		: base(data)
	{
		mcc = BitConverter.ToUInt16(data, 12);
		lac = BitConverter.ToUInt16(data, 14);
		cid = BitConverter.ToUInt16(data, 16);
		mnc = data[18];
		reserved = data[19];
	}
}
