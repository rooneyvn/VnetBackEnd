using System.Runtime.InteropServices;

namespace VNET_AT_Backend.Processors.Kafka;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class SensorInfo
{
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 30)]
	public byte[] reserverd3;

	[MarshalAs(UnmanagedType.U1)]
	public byte reserverd2;

	[MarshalAs(UnmanagedType.U2)]
	public ushort Sensor8;

	[MarshalAs(UnmanagedType.U2)]
	public ushort Sensor7;

	[MarshalAs(UnmanagedType.U2)]
	public ushort Sensor6;

	[MarshalAs(UnmanagedType.U2)]
	public ushort Sensor5;

	[MarshalAs(UnmanagedType.U1)]
	public byte reserverd1;

	[MarshalAs(UnmanagedType.U2)]
	public ushort Sensor4;

	[MarshalAs(UnmanagedType.U2)]
	public ushort Sensor3;

	[MarshalAs(UnmanagedType.U2)]
	public ushort Sensor2;

	[MarshalAs(UnmanagedType.U2)]
	public ushort Sensor1;

	[MarshalAs(UnmanagedType.I4)]
	public int length;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
	public byte[] reserverd;

	[MarshalAs(UnmanagedType.U2)]
	public ushort type;
}
