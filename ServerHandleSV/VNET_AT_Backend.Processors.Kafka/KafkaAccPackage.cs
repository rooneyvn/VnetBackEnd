using System;

namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaAccPackage
{
	public string deviceno { get; set; } = string.Empty;


	public int acc { get; set; }

	public DateTime dateTime { get; set; }

	public double lat { get; set; }

	public double lng { get; set; }

	public double speed { get; set; }

	public double direction { get; set; }

	public double alitude { get; set; }

	public int vid { get; set; }

	public string carlicense { get; set; } = string.Empty;


	public string groupName { get; set; } = string.Empty;

}
