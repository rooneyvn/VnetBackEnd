namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaStatePackage
{
	public string deviceno { get; set; } = string.Empty;


	public int state { get; set; }

	public int vid { get; set; }

	public string carlicense { get; set; } = string.Empty;


	public string groupName { get; set; } = string.Empty;

}
