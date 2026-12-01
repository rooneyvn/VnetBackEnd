namespace VNET_KAFKA_HANDLE;

public class KafkaMessageModel
{
	public string topicType { get; set; } = string.Empty;


	public string message { get; set; } = string.Empty;


	public KafkaMessageModel(string topicType, string message)
	{
		this.topicType = topicType;
		this.message = message;
	}
}
