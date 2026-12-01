using System;

namespace VNET_AT_Backend.Main;

public class RabbitHistoryItem
{
	public byte[] Data { get; set; } = Array.Empty<byte>();


	public Constants.TCPPackageType PackageType { get; set; }

	public DateTime Timestamp { get; set; }
}
