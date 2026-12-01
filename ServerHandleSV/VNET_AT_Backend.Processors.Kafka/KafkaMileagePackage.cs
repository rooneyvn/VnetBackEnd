using System;

namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaMileagePackage
{
	public string deviceno { get; set; } = string.Empty;


	public DateTime dateTime { get; set; }

	public uint mileage { get; set; }

	public int vid { get; set; }

	public string carlicense { get; set; } = string.Empty;


	public string groupName { get; set; } = string.Empty;

}
