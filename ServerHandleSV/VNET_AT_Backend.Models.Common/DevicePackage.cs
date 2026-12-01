using System;
using System.Globalization;
using System.Linq;

namespace VNET_AT_Backend.Models.Common;

public class DevicePackage
{
	public int SOF { get; set; } = 9252;


	public int package_length { get; set; }

	public DateTime timestamp { get; set; }

	public byte[] data_content { get; set; } = new byte[0];


	public int serial_number { get; set; }

	public int checksum { get; set; }

	public int EOF { get; set; } = 8995;


	public DevicePackage(byte[] data)
	{
		package_length = BitConverter.ToInt16(data, 4);
		string dateStr = Convert.ToHexString(data, 6, 6);
		timestamp = DateTime.ParseExact(dateStr, "ddMMyyHHmmss", CultureInfo.InvariantCulture);
		data_content = data.Skip(12).Take(package_length).ToArray();
		serial_number = BitConverter.ToInt16(data, package_length + 12);
		checksum = BitConverter.ToInt16(data, package_length + 14);
	}
}
