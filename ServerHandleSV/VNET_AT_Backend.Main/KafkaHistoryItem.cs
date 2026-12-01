using System;

namespace VNET_AT_Backend.Main;

public class KafkaHistoryItem
{
	public string Topic { get; set; } = string.Empty;


	public string Payload { get; set; } = string.Empty;


	public DateTime Timestamp { get; set; }
}
