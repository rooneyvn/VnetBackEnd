using System;
using MongoDB.Bson.Serialization.Attributes;

namespace VNET_AT_Backend.Models.DeviceData;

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


	[BsonIgnore]
	public string processor_model { get; set; } = string.Empty;


	public ZDriver()
	{
	}

	public ZDriver(DeviceInfo info, Constants.DriverAction action)
	{
		long timestamp_utc = new DateTimeOffset(info.DateTime).ToUnixTimeSeconds();
		id = long.Parse(Math.Abs(info.Id).ToString() + Math.Abs(timestamp_utc));
		timestamp = info.DateTime;
		driver_license = info.Driver.driver_license;
		device_id = info.Id;
		driver_name = info.Driver.driver_name;
		driver_rfid = info.Driver.rfid_tag;
		action_type = (int)action;
		latitude = (decimal)info.GPS.Latitude;
		longitude = (decimal)info.GPS.Longitude;
		previous_driver_license = info.Driver.previous_driver_license ?? string.Empty;
		processor_model = info.processor_model;
	}
}
