using System;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPGeneralPackage : TG102Package
{
	public byte battery_voltage { get; set; }

	public byte main_power_voltage { get; set; }

	public ushort number_of_open_door { get; set; }

	public ushort number_of_over_speed { get; set; }

	public byte static_state_01 { get; set; }

	public byte static_state_02 { get; set; }

	public byte static_state_03 { get; set; }

	public byte static_state_04 { get; set; }

	public byte static_state_05 { get; set; }

	public byte static_state_06 { get; set; }

	public TCPGeneralPackage(byte[] data)
		: base(data)
	{
		battery_voltage = data[12];
		main_power_voltage = data[13];
		number_of_open_door = BitConverter.ToUInt16(data, 14);
		number_of_over_speed = BitConverter.ToUInt16(data, 16);
		static_state_01 = data[18];
		static_state_02 = data[19];
		static_state_03 = data[20];
		static_state_04 = data[21];
		static_state_05 = data[22];
		static_state_06 = data[23];
	}
}
