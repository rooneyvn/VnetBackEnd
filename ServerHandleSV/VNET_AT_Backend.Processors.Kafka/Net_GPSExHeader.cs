using System.Runtime.InteropServices;

namespace VNET_AT_Backend.Processors.Kafka;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class Net_GPSExHeader
{
	[MarshalAs(UnmanagedType.U2)]
	public ushort Data;

	[MarshalAs(UnmanagedType.U2)]
	public ushort length;

	[MarshalAs(UnmanagedType.U1)]
	public byte count;

	[MarshalAs(UnmanagedType.U1)]
	public byte extype;
}
