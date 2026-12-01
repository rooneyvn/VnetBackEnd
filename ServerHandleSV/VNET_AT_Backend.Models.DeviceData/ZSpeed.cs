using System;
using System.Collections.Generic;
using System.Linq;
using MongoDB.Bson.Serialization.Attributes;
using MySqlConnector;
using VNET_AT_Backend.Ultils.Helpers;

namespace VNET_AT_Backend.Models.DeviceData;

[BsonIgnoreExtraElements]
public class ZSpeed
{
	public long id { get; set; }

	public long device_id { get; set; }

	public string device_imei { get; set; } = string.Empty;


	public string username { get; set; } = string.Empty;


	public DateTime timestamp { get; set; }

	[BsonIgnoreIfDefault]
	public long timestamp_utc { get; set; }

	[BsonIgnoreIfDefault]
	public long updatetime_utc { get; set; }

	[BsonIgnoreIfDefault]
	public double latitude { get; set; }

	[BsonIgnoreIfDefault]
	public double longitude { get; set; }

	[BsonIgnoreIfDefault]
	public string address { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public string driver_code { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public string driver_name { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public int speed { get; set; }

	[BsonIgnoreIfDefault]
	public string history { get; set; } = string.Empty;


	public ZSpeed(DeviceInfo device)
	{
		try
		{
			id = long.Parse(Math.Abs(device.Id).ToString() + Math.Abs(device.TimestampUTC));
			device_id = device.Id;
			device_imei = device.IMEI;
			username = device.User.UserName;
			timestamp = device.DateTime;
			timestamp_utc = device.TimestampUTC;
			updatetime_utc = device.UpdateTimeUTC;
			latitude = device.GPS.Latitude;
			longitude = device.GPS.Longitude;
			address = device.GPS.Address;
			driver_code = device.Driver.driver_license;
			driver_name = device.Driver.driver_name;
			speed = (int)device.GPS.Speed;
			if (!string.IsNullOrEmpty(device.Speed.HistorySpeed))
			{
				List<string> s = device.Speed.HistorySpeed.Split(",").ToList();
				if (s.Count((string a) => a != "0") > 0)
				{
					history = device.Speed.HistorySpeed;
				}
				else
				{
					history = "0x" + s.Count;
				}
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("ZSpeed convert from DeviceInfo error: " + ex.Message);
		}
	}

	public ZSpeed(MySqlDataReader data, long device_id)
	{
		long timeutc = data.GetInt64Safe("timestamp_utc");
		id = long.Parse(device_id.ToString() + timeutc);
		this.device_id = device_id;
		device_imei = data.GetStringSafe("device_imei");
		timestamp_utc = timeutc;
		timestamp = DateTimeHelper.UnixTimeStampToDateTime(timeutc).AddHours(7.0);
		updatetime_utc = data.GetInt64Safe("updatetime_utc");
		latitude = data.GetDoubleSafe("latitude");
		longitude = data.GetDoubleSafe("longitude");
		address = data.GetStringSafe("address");
		driver_code = data.GetStringSafe("driver_code");
		speed = data.GetInt32Safe("speed");
		history = data.GetStringSafe("history");
	}
}
