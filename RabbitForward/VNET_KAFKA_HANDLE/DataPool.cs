using System.Collections.Generic;
using VNET_KAFKA_HANDLE.Utils;

namespace VNET_KAFKA_HANDLE;

public class DataPool
{
	public static int MAXQUEUE = 1000;

	public static Queue<KafkaMessageModel> kafka_messages { get; set; } = new Queue<KafkaMessageModel>();


	public static bool PushDataToQueue(string topicType, string message)
	{
		if (kafka_messages.Count > MAXQUEUE)
		{
			return false;
		}
		KafkaMessageModel package = new KafkaMessageModel(topicType, message);
		lock (kafka_messages)
		{
			kafka_messages.Enqueue(package);
		}
		if (kafka_messages.Count % (MAXQUEUE / 10) == 0)
		{
			MyLogger.writeLine("Queuing, Queue size: " + kafka_messages.Count);
		}
		return true;
	}

	public static List<KafkaMessageModel> TakePakageForTransfer()
	{
		int count = 0;
		List<KafkaMessageModel> rs = new List<KafkaMessageModel>();
		while (kafka_messages.Count > 0)
		{
			lock (kafka_messages)
			{
				rs.Add(kafka_messages.Dequeue());
			}
			if (kafka_messages.Count % (MAXQUEUE / 10) == 0)
			{
				MyLogger.writeLine("Dequeuing, Queue size: " + kafka_messages.Count);
			}
			count++;
			if (count == MAXQUEUE)
			{
				break;
			}
		}
		return rs;
	}
}
