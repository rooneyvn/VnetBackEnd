using System;
using MongoDB.Bson.Serialization.Attributes;

namespace VNET_AT_Backend.Models.DeviceData;

[BsonIgnoreExtraElements]
public class DriverViolation
{
	public long id { get; set; }

	public DateTime timestamp { get; set; }

	public string driver_license { get; set; } = string.Empty;


	public string vehicle_plate { get; set; } = string.Empty;


	public long device_id { get; set; }

	public string imei { get; set; } = string.Empty;


	public string driver_name { get; set; } = string.Empty;


	public int speed { get; set; }

	public double lat { get; set; }

	public double lon { get; set; }

	public string behavior { get; set; } = string.Empty;

}
