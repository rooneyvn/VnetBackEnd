using System.Runtime.InteropServices;

namespace VNET_AT_Backend.Processors.Kafka;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class SensorInfoNoHub
{
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
	public byte[] reserverd4;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
	public byte[] Sensor10;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
	public byte[] Sensor9;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
	public byte[] OperationCode;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
	public byte[] NetworkAdressOfRecipient;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
	public byte[] Prefix;

	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 12)]
	public byte[] reserverd5;
}
