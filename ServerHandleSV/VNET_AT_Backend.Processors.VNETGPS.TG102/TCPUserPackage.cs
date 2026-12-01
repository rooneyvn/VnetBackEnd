using System;
using System.Linq;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPUserPackage : TG102Package
{
	public ushort data_type { get; set; }

	public byte[] original_data { get; set; }

	public TCPUserPackage(byte[] data)
		: base(data)
	{
		data_type = BitConverter.ToUInt16(data, 12);
		original_data = data.Skip(14).Take(base.length_of_content - 2).ToArray();
	}
}
