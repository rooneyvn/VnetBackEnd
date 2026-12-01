using System;
using System.Data.Common;
using MySqlConnector;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models;

public class DeviceLastData
{
	public long id { get; set; }

	public long device_id { get; set; }

	public string device_imei { get; set; } = string.Empty;


	public long user_id { get; set; }

	public string username { get; set; } = string.Empty;


	public long timestamp_utc { get; set; }

	public long updatetime_utc { get; set; }

	public DateTime trktime { get; set; }

	public DateTime updatetime { get; set; }

	public double latitude { get; set; }

	public double longitude { get; set; }

	public int altitude { get; set; }

	public int satellites { get; set; }

	public double speed { get; set; }

	public int direction { get; set; }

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

	public double today_distance_total { get; set; }

	public double today_duration_total { get; set; }

	public int input { get; set; }

	public double mileage { get; set; }

	public string drivercode { get; set; } = string.Empty;


	public string pre_drivercode { get; set; } = string.Empty;


	public int geofence_id { get; set; }

	public long last_time_driving { get; set; }

	public long start_engine_on_stop_ts { get; set; }

	public long start_status_ts { get; set; }

	public int today_engine_on { get; set; }

	public int today_engine_on_stop { get; set; }

	public long updatetime_gps { get; set; }

	public string driver_name { get; set; } = string.Empty;


	public string driver_info { get; set; } = string.Empty;


	public string history_speed { get; set; } = string.Empty;


	public double week_driving_total { get; set; }

	public int today_stop_count { get; set; }

	public int today_number_speed_violations { get; set; }

	public DeviceLastData()
	{
	}

	public DeviceLastData(MySqlDataReader r)
	{
		id = ((((DbDataReader)(object)r)["id"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["id"]));
		device_id = ((((DbDataReader)(object)r)["device_id"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["device_id"]));
		device_imei = ((((DbDataReader)(object)r)["device_imei"] is DBNull) ? string.Empty : ((DbDataReader)(object)r).GetString(((DbDataReader)(object)r).GetOrdinal("device_imei")));
		user_id = ((((DbDataReader)(object)r)["user_id"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["user_id"]));
		username = ((((DbDataReader)(object)r)["username"] is DBNull) ? string.Empty : ((DbDataReader)(object)r).GetString(((DbDataReader)(object)r).GetOrdinal("username")));
		timestamp_utc = ((((DbDataReader)(object)r)["timestamp_utc"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["timestamp_utc"]));
		updatetime_utc = ((((DbDataReader)(object)r)["updatetime_utc"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["updatetime_utc"]));
		trktime = ((((DbDataReader)(object)r)["trktime"] is DBNull) ? DateTime.MinValue : ((DbDataReader)(object)r).GetDateTime(((DbDataReader)(object)r).GetOrdinal("trktime")));
		updatetime = ((((DbDataReader)(object)r)["updatetime"] is DBNull) ? DateTime.MinValue : ((DbDataReader)(object)r).GetDateTime(((DbDataReader)(object)r).GetOrdinal("updatetime")));
		latitude = ((((DbDataReader)(object)r)["latitude"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("latitude")));
		longitude = ((((DbDataReader)(object)r)["longitude"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("longitude")));
		altitude = ((!(((DbDataReader)(object)r)["altitude"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("altitude")) : 0);
		satellites = ((!(((DbDataReader)(object)r)["satellites"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("satellites")) : 0);
		speed = ((((DbDataReader)(object)r)["speed"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("speed")));
		direction = ((!(((DbDataReader)(object)r)["direction"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("direction")) : 0);
		address = ((((DbDataReader)(object)r)["address"] is DBNull) ? string.Empty : ((DbDataReader)(object)r).GetString(((DbDataReader)(object)r).GetOrdinal("address")));
		gsm_signal = ((!(((DbDataReader)(object)r)["gsm_signal"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("gsm_signal")) : 0);
		gsm_level = ((!(((DbDataReader)(object)r)["gsm_level"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("gsm_level")) : 0);
		input1 = ((!(((DbDataReader)(object)r)["input1"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input1")) : 0);
		input2 = ((!(((DbDataReader)(object)r)["input2"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input2")) : 0);
		input3 = ((!(((DbDataReader)(object)r)["input3"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input3")) : 0);
		input4 = ((!(((DbDataReader)(object)r)["input4"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input4")) : 0);
		input5 = ((!(((DbDataReader)(object)r)["input5"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input5")) : 0);
		input6 = ((!(((DbDataReader)(object)r)["input6"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input6")) : 0);
		input7 = ((!(((DbDataReader)(object)r)["input7"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input7")) : 0);
		input8 = ((!(((DbDataReader)(object)r)["input8"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input8")) : 0);
		input9 = ((!(((DbDataReader)(object)r)["input9"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input9")) : 0);
		input10 = ((!(((DbDataReader)(object)r)["input10"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input10")) : 0);
		input11 = ((!(((DbDataReader)(object)r)["input11"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input11")) : 0);
		input12 = ((!(((DbDataReader)(object)r)["input12"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input12")) : 0);
		input13 = ((!(((DbDataReader)(object)r)["input13"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input13")) : 0);
		input14 = ((!(((DbDataReader)(object)r)["input14"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input14")) : 0);
		input15 = ((!(((DbDataReader)(object)r)["input15"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input15")) : 0);
		odo1 = ((((DbDataReader)(object)r)["odo1"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("odo1")));
		odo2 = ((((DbDataReader)(object)r)["odo2"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("odo2")));
		odo3 = ((((DbDataReader)(object)r)["odo3"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("odo3")));
		odo4 = ((((DbDataReader)(object)r)["odo4"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("odo4")));
		odo5 = ((((DbDataReader)(object)r)["odo5"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("odo5")));
		power_out_status = ((!(((DbDataReader)(object)r)["power_out_status"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("power_out_status")) : 0);
		power_voltage = ((((DbDataReader)(object)r)["power_voltage"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("power_voltage")));
		battery_voltage = ((((DbDataReader)(object)r)["battery_voltage"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("battery_voltage")));
		battery_percent = ((((DbDataReader)(object)r)["battery_percent"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("battery_percent")));
		battery_level = ((!(((DbDataReader)(object)r)["battery_level"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("battery_level")) : 0);
		battery_ischarged = ((!(((DbDataReader)(object)r)["battery_ischarged"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("battery_ischarged")) : 0);
		memory_type = ((!(((DbDataReader)(object)r)["memory_type"] is DBNull)) ? Convert.ToInt32(((DbDataReader)(object)r)["memory_type"]) : 0);
		memory_status = ((!(((DbDataReader)(object)r)["memory_status"] is DBNull)) ? Convert.ToInt32(((DbDataReader)(object)r)["memory_status"]) : 0);
		device_temperature = ((!(((DbDataReader)(object)r)["device_temperature"] is DBNull)) ? Convert.ToInt32(((DbDataReader)(object)r)["device_temperature"]) : 0);
		device_uptime = ((((DbDataReader)(object)r)["device_uptime"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("device_uptime")));
		status = ((!(((DbDataReader)(object)r)["status"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("status")) : 0);
		status_duration = ((((DbDataReader)(object)r)["status_duration"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("status_duration")));
		today_distance = ((((DbDataReader)(object)r)["today_distance"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("today_distance")));
		today_move_duration = ((((DbDataReader)(object)r)["today_move_duration"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("today_move_duration")));
		today_driving_total = ((((DbDataReader)(object)r)["today_driving_total"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("today_driving_total")));
		today_driving_current = ((((DbDataReader)(object)r)["today_driving_current"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("today_driving_current")));
		today_driving_over4h = ((!(((DbDataReader)(object)r)["today_driving_over4h"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("today_driving_over4h")) : 0);
		today_distance_total = ((((DbDataReader)(object)r)["today_distance_total"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("today_distance_total")));
		today_duration_total = ((((DbDataReader)(object)r)["today_duration_total"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("today_duration_total")));
		input = ((!(((DbDataReader)(object)r)["input"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("input")) : 0);
		mileage = ((((DbDataReader)(object)r)["mileage"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("mileage")));
		drivercode = ((((DbDataReader)(object)r)["drivercode"] is DBNull) ? string.Empty : ((DbDataReader)(object)r).GetString(((DbDataReader)(object)r).GetOrdinal("drivercode")));
		pre_drivercode = ((((DbDataReader)(object)r)["pre_drivercode"] is DBNull) ? string.Empty : ((DbDataReader)(object)r).GetString(((DbDataReader)(object)r).GetOrdinal("pre_drivercode")));
		geofence_id = ((!(((DbDataReader)(object)r)["geofence_id"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("geofence_id")) : 0);
		last_time_driving = ((((DbDataReader)(object)r)["last_time_driving"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["last_time_driving"]));
		start_engine_on_stop_ts = ((((DbDataReader)(object)r)["start_engine_on_stop_ts"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["start_engine_on_stop_ts"]));
		start_status_ts = ((((DbDataReader)(object)r)["start_status_ts"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["start_status_ts"]));
		today_engine_on = ((!(((DbDataReader)(object)r)["today_engine_on"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("today_engine_on")) : 0);
		today_engine_on_stop = ((!(((DbDataReader)(object)r)["today_engine_on_stop"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("today_engine_on_stop")) : 0);
		updatetime_gps = ((((DbDataReader)(object)r)["updatetime_gps"] is DBNull) ? 0 : Convert.ToInt64(((DbDataReader)(object)r)["updatetime_gps"]));
		driver_name = ((((DbDataReader)(object)r)["driver_name"] is DBNull) ? string.Empty : ((DbDataReader)(object)r).GetString(((DbDataReader)(object)r).GetOrdinal("driver_name")));
		driver_info = ((((DbDataReader)(object)r)["driver_info"] is DBNull) ? string.Empty : ((DbDataReader)(object)r).GetString(((DbDataReader)(object)r).GetOrdinal("driver_info")));
		history_speed = ((((DbDataReader)(object)r)["history_speed"] is DBNull) ? string.Empty : ((DbDataReader)(object)r).GetString(((DbDataReader)(object)r).GetOrdinal("history_speed")));
		week_driving_total = ((((DbDataReader)(object)r)["week_driving_total"] is DBNull) ? 0.0 : ((DbDataReader)(object)r).GetDouble(((DbDataReader)(object)r).GetOrdinal("week_driving_total")));
		today_stop_count = ((!(((DbDataReader)(object)r)["today_stop_count"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("today_stop_count")) : 0);
		today_number_speed_violations = ((!(((DbDataReader)(object)r)["today_number_speed_violations"] is DBNull)) ? ((DbDataReader)(object)r).GetInt32(((DbDataReader)(object)r).GetOrdinal("today_number_speed_violations")) : 0);
	}

	public static DeviceLastData? GetByDeviceId(long device_id)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected O, but got Unknown
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = "SELECT * FROM tbl_lastdata_topgps WHERE device_id = @device_id LIMIT 1;";
			MySqlCommand command = new MySqlCommand(cmd, connection);
			command.Parameters.AddWithValue("@device_id", (object)device_id);
			MySqlDataReader data = command.ExecuteReader();
			try
			{
				if (((DbDataReader)(object)data).Read())
				{
					return new DeviceLastData(data);
				}
				return null;
			}
			finally
			{
				((IDisposable)data)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)connection)?.Dispose();
		}
	}

	public ZData ToZData()
	{
		return new ZData
		{
			device_id = device_id,
			device_imei = device_imei,
			username = username,
			timestamp = trktime,
			timestamp_utc = timestamp_utc,
			updatetime_utc = updatetime_utc,
			latitude = latitude,
			longitude = longitude,
			altitude = altitude,
			satellites = satellites,
			speed = speed,
			direction = direction,
			address = address,
			gsm_signal = gsm_signal,
			gsm_level = gsm_level,
			input1 = input1,
			input2 = input2,
			input3 = input3,
			input4 = input4,
			input5 = input5,
			input6 = input6,
			input7 = input7,
			input8 = input8,
			input9 = input9,
			input10 = input10,
			input11 = input11,
			input12 = input12,
			input13 = input13,
			input14 = input14,
			input15 = input15,
			odo1 = odo1,
			odo2 = odo2,
			odo3 = odo3,
			odo4 = odo4,
			odo5 = odo5,
			power_out_status = power_out_status,
			power_voltage = power_voltage,
			battery_voltage = battery_voltage,
			battery_percent = battery_percent,
			battery_level = battery_level,
			battery_ischarged = battery_ischarged,
			memory_type = memory_type,
			memory_status = memory_status,
			device_temperature = device_temperature,
			device_uptime = device_uptime,
			status = status,
			status_duration = status_duration,
			today_distance = today_distance,
			today_move_duration = today_move_duration,
			today_driving_total = today_driving_total,
			today_driving_current = today_driving_current,
			today_driving_over4h = today_driving_over4h,
			input = input,
			mileage = mileage,
			geofence_id = geofence_id,
			driver_code = drivercode,
			driver_info = driver_info
		};
	}
}
