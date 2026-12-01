using System;
using MongoDB.Bson.Serialization.Attributes;

namespace VNET_REPORT_APIS.Models.DeviceData;

[BsonIgnoreExtraElements]
public class ZDriver
{
	public long id { get; set; }

	public DateTime timestamp { get; set; }

	public string driver_license { get; set; } = string.Empty;


	public long device_id { get; set; }

	public string driver_name { get; set; } = string.Empty;


	public string driver_rfid { get; set; } = string.Empty;


	public int action_type { get; set; }

	public decimal latitude { get; set; }

	public decimal longitude { get; set; }

	public string previous_driver_license { get; set; } = string.Empty;

}
