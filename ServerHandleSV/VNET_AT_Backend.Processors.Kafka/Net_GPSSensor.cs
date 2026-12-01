using System.Runtime.InteropServices;

namespace VNET_AT_Backend.Processors.Kafka;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public class Net_GPSSensor
{
	[MarshalAs(UnmanagedType.Struct)]
	public SensorInfo SensorInfo;
}
