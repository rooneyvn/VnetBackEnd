using System;
using System.Globalization;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public abstract class TG102Package
{
	public ushort SOF { get; set; } = 9252;


	public Constants.TCPPackageType package_type { get; set; }

	public ushort length_of_content { get; set; }

	public DateTime datetime { get; set; }

	public ushort serial_number { get; set; }

	public ushort checksum { get; set; }

	public ushort EOF { get; set; } = 8995;


	public TG102Package(byte[] data)
	{
		package_type = (Constants.TCPPackageType)BitConverter.ToUInt16(data, 2);
		length_of_content = BitConverter.ToUInt16(data, 4);
		string dateStr = Convert.ToHexString(data, 6, 6);
		datetime = DateTime.ParseExact(dateStr, "ddMMyyHHmmss", CultureInfo.InvariantCulture);
		serial_number = BitConverter.ToUInt16(data, 12 + length_of_content);
		checksum = BitConverter.ToUInt16(data, 12 + length_of_content + 2);
	}

	public virtual bool IsValid()
	{
		return true;
	}
}
