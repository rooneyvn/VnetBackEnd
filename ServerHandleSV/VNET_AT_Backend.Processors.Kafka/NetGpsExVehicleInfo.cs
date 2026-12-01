using System.Runtime.InteropServices;

namespace VNET_AT_Backend.Processors.Kafka;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class NetGpsExVehicleInfo
{
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 24)]
	public byte[] reserverd2;

	[MarshalAs(UnmanagedType.U4)]
	public uint mileage;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
	public byte[] reserverd1;

	[MarshalAs(UnmanagedType.U1)]
	public bool accState;

	[MarshalAs(UnmanagedType.I4)]
	public int length;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
	public byte[] reserverd;

	[MarshalAs(UnmanagedType.U2)]
	public ushort type;
}
