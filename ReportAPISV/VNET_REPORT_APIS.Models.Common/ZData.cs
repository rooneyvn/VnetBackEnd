using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace VNET_REPORT_APIS.Models.Common;

[BsonIgnoreExtraElements]
public class ZData
{
	public long id { get; set; }

	public long device_id { get; set; }

	public string device_imei { get; set; } = string.Empty;


	public string username { get; set; } = string.Empty;


	public long timestamp_utc { get; set; }

	public long updatetime_utc { get; set; }

	public DateTime timestamp { get; set; }

	public double latitude { get; set; }

	public double longitude { get; set; }

	public int altitude { get; set; }

	public int satellites { get; set; }

	public double speed { get; set; }

	public string history { get; set; } = string.Empty;


	public double direction { get; set; }

	public string address { get; set; } = string.Empty;


	public int gsm_signal { get; set; }

	public int gsm_level { get; set; }

	public int input1 { get; set; }

	public int input2 { get; set; }

	public int input3 { get; set; }

	public int input4 { get; set; }

	public int input5 { get; set; }

	public int input6 { get; set; }

	public int input7 { get; set; }

	public int input8 { get; set; }

	public int input9 { get; set; }

	public int input10 { get; set; }

	public int input11 { get; set; }

	public int input12 { get; set; }

	[BsonDefaultValue(-1)]
	[BsonRepresentation(BsonType.Int32)]
	public int input13 { get; set; }

	public int input14 { get; set; }

	public int input15 { get; set; }

	public double odo1 { get; set; }

	public double odo2 { get; set; }

	public double odo3 { get; set; }

	public double odo4 { get; set; }

	public double odo5 { get; set; }

	public int power_out_status { get; set; }

	public double power_voltage { get; set; }

	public double battery_voltage { get; set; }

	public double battery_percent { get; set; }

	public int battery_level { get; set; }

	public int battery_ischarged { get; set; }

	public int memory_type { get; set; }

	public int memory_status { get; set; }

	public int device_temperature { get; set; }

	public double device_uptime { get; set; }

	public int status { get; set; }

	public double status_duration { get; set; }

	public double today_distance { get; set; }

	public double today_move_duration { get; set; }

	public double today_driving_total { get; set; }

	public double today_driving_current { get; set; }

	public int today_driving_over4h { get; set; }

	public int input { get; set; }

	public double mileage { get; set; }

	public long geofence_id { get; set; }

	public string driver_code { get; set; } = string.Empty;


	public long toll_station_id { get; set; }

	public string driver_info { get; set; } = string.Empty;


	public double param_distance { get; set; }

	public ZData()
	{
	}

	public ZData(DateTime timestamp)
	{
		this.timestamp = timestamp;
	}
}
