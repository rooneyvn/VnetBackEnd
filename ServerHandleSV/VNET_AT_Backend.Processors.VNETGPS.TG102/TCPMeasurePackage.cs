using System;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPMeasurePackage : TG102Package
{
	public ushort adc1 { get; set; }

	public ushort adc2 { get; set; }

	public ushort adc3 { get; set; }

	public ushort adc4 { get; set; }

	public uint number_of_pulse1 { get; set; }

	public uint pulse_width1 { get; set; }

	public uint number_of_pulse2 { get; set; }

	public uint pulse_width2 { get; set; }

	public ushort level { get; set; }

	public ushort measure1 { get; set; }

	public ushort measure2 { get; set; }

	public TCPMeasurePackage(byte[] data)
		: base(data)
	{
		adc1 = BitConverter.ToUInt16(data, 12);
		adc2 = BitConverter.ToUInt16(data, 14);
		adc3 = BitConverter.ToUInt16(data, 16);
		adc4 = BitConverter.ToUInt16(data, 18);
		number_of_pulse1 = BitConverter.ToUInt32(data, 20);
		pulse_width1 = BitConverter.ToUInt32(data, 24);
		number_of_pulse2 = BitConverter.ToUInt32(data, 28);
		pulse_width2 = BitConverter.ToUInt32(data, 32);
		level = BitConverter.ToUInt16(data, 36);
		measure1 = BitConverter.ToUInt16(data, 38);
		measure2 = BitConverter.ToUInt16(data, 40);
	}
}
