using System.Runtime.InteropServices;

namespace VNET_AT_Backend.Processors.Kafka;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class Net_GPSEx
{
	[MarshalAs(UnmanagedType.Struct)]
	public SensorInfoNoHub SensorInfoNoHub;

	[MarshalAs(UnmanagedType.Struct)]
	public SensorInfo SensorInfo;

	[MarshalAs(UnmanagedType.Struct)]
	public NetGpsExSpeedsInfo SpeedInfo;

	[MarshalAs(UnmanagedType.Struct)]
	public NetGpsExGPSAdvanced GPSAdvanced;

	[MarshalAs(UnmanagedType.Struct)]
	public NetGpsExVehicleInfo VehicleInfo;

	[MarshalAs(UnmanagedType.U2)]
	public ushort length;

	[MarshalAs(UnmanagedType.U1)]
	public byte count;

	[MarshalAs(UnmanagedType.U1)]
	public byte extype;
}
