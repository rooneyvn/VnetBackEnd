using System.Runtime.InteropServices;

namespace VNET_AT_Backend.Processors.Kafka;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class NetGpsExGPSAdvanced
{
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 28)]
	public byte[] reserver;

	[MarshalAs(UnmanagedType.U1)]
	public byte planetNum;

	[MarshalAs(UnmanagedType.U1)]
	public byte rssi;

	[MarshalAs(UnmanagedType.U2)]
	public ushort hdop;

	[MarshalAs(UnmanagedType.I4)]
	public int length;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
	public byte[] reserverd;

	[MarshalAs(UnmanagedType.U2)]
	public ushort type;
}
