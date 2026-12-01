using System;

namespace VNET_AT_Backend.Main;

public class TG102HistoryItem
{
	public byte[] Data { get; set; } = Array.Empty<byte>();


	public Constants.TCPPackageType PackageType { get; set; }

	public string ProcessorType { get; set; } = string.Empty;


	public DateTime Timestamp { get; set; }
}
