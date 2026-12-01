using System;

namespace VNET_AT_Backend.Main;

public class ProtrackHistoryItem
{
	public string Message { get; set; } = string.Empty;


	public string ProcessorType { get; set; } = string.Empty;


	public DateTime Timestamp { get; set; }
}
