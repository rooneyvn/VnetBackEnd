using System;

namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaDrivingStatusPackage
{
	public string vehicleNumber { get; set; } = string.Empty;


	public string driverName { get; set; } = string.Empty;


	public string driverCard { get; set; } = string.Empty;


	public DateTime currentTime { get; set; }

	public int status { get; set; }

	public KafkaGpsInfoPackage gpsInfo { get; set; } = new KafkaGpsInfoPackage();


	public string address { get; set; } = string.Empty;

}
