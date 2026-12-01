using System;
using MongoDB.Bson.Serialization.Attributes;

namespace VNET_REPORT_APIS.Models.DeviceData;

[BsonIgnoreExtraElements]
public class ZSpeed
{
	public long id { get; set; }

	public long device_id { get; set; }

	public string device_imei { get; set; } = string.Empty;


	public string username { get; set; } = string.Empty;


	public DateTime timestamp { get; set; }

	public long timestamp_utc { get; set; }

	public long updatetime_utc { get; set; }

	public double latitude { get; set; }

	public double longitude { get; set; }

	public string address { get; set; } = string.Empty;


	public string driver_code { get; set; } = string.Empty;


	public string driver_name { get; set; } = string.Empty;


	public int speed { get; set; }

	public string history { get; set; } = string.Empty;

}
