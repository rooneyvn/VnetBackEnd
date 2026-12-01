using System.Runtime.InteropServices;

namespace VNET_AT_Backend.Processors.Kafka;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class NetGpsExSpeedsInfo
{
	[MarshalAs(UnmanagedType.U1)]
	public byte historySpeedNum;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 30)]
	public byte[] historySpeed;

	[MarshalAs(UnmanagedType.U1)]
	public byte ioState;

	[MarshalAs(UnmanagedType.I4)]
	public int length;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
	public byte[] reserverd;

	[MarshalAs(UnmanagedType.U2)]
	public ushort type;
}
