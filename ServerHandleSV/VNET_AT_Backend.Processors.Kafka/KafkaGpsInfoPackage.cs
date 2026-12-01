namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaGpsInfoPackage
{
	public double lat { get; set; }

	public double lng { get; set; }

	public double speed { get; set; }

	public double altitude { get; set; }

	public double direction { get; set; }
}
