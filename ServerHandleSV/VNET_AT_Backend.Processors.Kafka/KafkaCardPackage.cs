using System;

namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaCardPackage
{
	public string vehicleNumber { get; set; } = string.Empty;


	public string driverName { get; set; } = string.Empty;


	public string certNumber { get; set; } = string.Empty;


	public int workType { get; set; }

	public DateTime workTime { get; set; }

	public KafkaGpsInfoPackage gpsInfo { get; set; } = new KafkaGpsInfoPackage();


	public string address { get; set; } = string.Empty;

}
