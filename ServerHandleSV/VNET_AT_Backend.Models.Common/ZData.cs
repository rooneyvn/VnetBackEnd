using System;
using System.Collections.Generic;
using MongoDB.Bson.Serialization.Attributes;
using MySqlConnector;
using Newtonsoft.Json;
using VNET_AT_Backend.Models.Others;
using VNET_AT_Backend.Ultils.Helpers;

namespace VNET_AT_Backend.Models.Common;

[BsonIgnoreExtraElements]
public class ZData
{
	public long id { get; set; }

	public long device_id { get; set; }

	public string device_imei { get; set; } = string.Empty;


	public string username { get; set; } = string.Empty;


	public int timestamp_utc { get; set; }

	public int updatetime_utc { get; set; }

	public DateTime timestamp { get; set; }

	[BsonIgnoreIfDefault]
	public double latitude { get; set; }

	[BsonIgnoreIfDefault]
	public double longitude { get; set; }

	[BsonIgnoreIfDefault]
	public int altitude { get; set; }

	[BsonIgnoreIfDefault]
	public int satellites { get; set; }

	[BsonIgnoreIfDefault]
	public double speed { get; set; }

	[BsonIgnoreIfDefault]
	public double direction { get; set; }

	[BsonIgnoreIfDefault]
	public int gsm_signal { get; set; }

	[BsonIgnoreIfDefault]
	public int gsm_level { get; set; }

	[BsonIgnoreIfDefault]
	public int input1 { get; set; }

	[BsonIgnoreIfDefault]
	public int input2 { get; set; }

	[BsonIgnoreIfDefault]
	public int input3 { get; set; }

	[BsonIgnoreIfDefault]
	public int input4 { get; set; }

	[BsonIgnoreIfDefault]
	public int input5 { get; set; }

	[BsonIgnoreIfDefault]
	public int input6 { get; set; }

	[BsonIgnoreIfDefault]
	public int input7 { get; set; }

	[BsonIgnoreIfDefault]
	public int input8 { get; set; }

	[BsonIgnoreIfDefault]
	public int input9 { get; set; }

	[BsonIgnoreIfDefault]
	public int input10 { get; set; }

	[BsonIgnoreIfDefault]
	public int input11 { get; set; }

	[BsonIgnoreIfDefault]
	public int input12 { get; set; }

	[BsonIgnoreIfDefault]
	public int input13 { get; set; }

	[BsonIgnoreIfDefault]
	public int input14 { get; set; }

	[BsonIgnoreIfDefault]
	public int input15 { get; set; }

	[BsonIgnoreIfDefault]
	public double odo1 { get; set; }

	[BsonIgnoreIfDefault]
	public double odo2 { get; set; }

	[BsonIgnoreIfDefault]
	public double odo3 { get; set; }

	[BsonIgnoreIfDefault]
	public double odo4 { get; set; }

	[BsonIgnoreIfDefault]
	public double odo5 { get; set; }

	[BsonIgnoreIfDefault]
	public int power_out_status { get; set; }

	[BsonIgnoreIfDefault]
	public double power_voltage { get; set; }

	[BsonIgnoreIfDefault]
	public double battery_voltage { get; set; }

	[BsonIgnoreIfDefault]
	public double battery_percent { get; set; }

	[BsonIgnoreIfDefault]
	public int battery_level { get; set; }

	[BsonIgnoreIfDefault]
	public int battery_ischarged { get; set; }

	[BsonIgnoreIfDefault]
	public int memory_type { get; set; }

	[BsonIgnoreIfDefault]
	public int memory_status { get; set; }

	[BsonIgnoreIfDefault]
	public int device_temperature { get; set; }

	[BsonIgnoreIfDefault]
	public double device_uptime { get; set; }

	[BsonIgnoreIfDefault]
	public int status { get; set; }

	[BsonIgnoreIfDefault]
	public double status_duration { get; set; }

	[BsonIgnoreIfDefault]
	public double today_distance { get; set; }

	[BsonIgnoreIfDefault]
	public double today_move_duration { get; set; }

	[BsonIgnoreIfDefault]
	public double today_driving_total { get; set; }

	[BsonIgnoreIfDefault]
	public double today_driving_current { get; set; }

	[BsonIgnoreIfDefault]
	public int today_driving_over4h { get; set; }

	[BsonIgnoreIfDefault]
	public int is_history { get; set; }

	[BsonIgnoreIfDefault]
	public int input { get; set; }

	[BsonIgnoreIfDefault]
	public double mileage { get; set; }

	[BsonIgnoreIfDefault]
	public int geofence_id { get; set; }

	[BsonIgnoreIfNull]
	public string driver_code { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public long toll_station_id { get; set; }

	[BsonIgnoreIfNull]
	public string driver_info { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public int today_number_speed_violations { get; set; }

	[BsonIgnoreIfDefault]
	public double param_distance { get; set; }

	[BsonIgnoreIfDefault]
	public List<SensorData>? fuel_levels { get; set; }

	[BsonIgnoreIfDefault]
	public List<SensorData>? temperatures { get; set; }

	[BsonIgnore]
	public string processor_model { get; set; } = string.Empty;


	[BsonIgnore]
	public string number_plate { get; set; } = string.Empty;


	[BsonIgnore]
	public string car_type_name { get; set; } = string.Empty;


	[BsonIgnore]
	public string transport_type_code { get; set; } = string.Empty;


	public ZData(DeviceInfo info, bool isHistory = false)
	{
		try
		{
			string text = Math.Abs(info.Id).ToString();
			long key = Math.Abs(info.TimestampUTC);
			id = long.Parse(text + key);
			device_id = (int)info.Id;
			device_imei = info.IMEI;
			username = info.User.UserName;
			timestamp_utc = (int)info.TimestampUTC;
			timestamp = info.DateTime;
			updatetime_utc = (int)info.UpdateTimeUTC;
			latitude = info.GPS.Latitude;
			longitude = info.GPS.Longitude;
			altitude = (int)info.GPS.Altitude;
			speed = info.GPS.Speed;
			direction = info.GPS.Heading;
			input1 = info.Measurement.Input1;
			input2 = info.Measurement.Input2;
			input3 = info.Measurement.Input3;
			input4 = info.Measurement.Input4;
			input5 = info.Measurement.Input5;
			input6 = info.Measurement.Input6;
			input7 = info.Measurement.Input7;
			input8 = info.Measurement.Input8;
			input9 = info.Measurement.Input9;
			input10 = info.Measurement.Input10;
			input11 = info.Measurement.Input11;
			input12 = info.Measurement.Input12;
			input13 = info.Measurement.Input13;
			input14 = info.Measurement.Input14;
			input15 = info.Measurement.Input15;
			odo1 = info.Measurement.Odo1;
			odo2 = info.Measurement.Odo2;
			odo3 = info.Measurement.Odo3;
			odo4 = info.Measurement.Odo4;
			odo5 = info.Measurement.Odo5;
			satellites = info.General.Satellite;
			gsm_signal = info.General.GSMSignal;
			gsm_level = info.General.GsmLevel;
			power_out_status = info.General.PowerOutStatus;
			power_voltage = info.General.PowerVol;
			battery_voltage = info.General.BatteryVol;
			battery_percent = info.General.BatteryPercent;
			battery_level = info.General.BatteryLevel;
			battery_ischarged = (info.General.BatteryIsCharged ? 1 : 0);
			memory_type = info.General.MemoryType;
			memory_status = info.General.MemoryStatus;
			device_temperature = info.General.Temperature;
			device_uptime = info.General.Uptime;
			status = (int)info.General.Status;
			status_duration = info.LastData.StatusDuration;
			today_distance = info.LastData.TodayDistance;
			today_move_duration = info.LastData.TodayMoving;
			today_driving_total = (double)info.Driver.today_driving_time;
			today_driving_current = (double)info.Driver.current_driving_time;
			today_driving_over4h = info.Driver.today_drivingover4h_no;
			input = info.General.Input;
			mileage = info.GPS.Mileage;
			driver_code = info.Driver.driver_license;
			DriverInfo driver_info = new DriverInfo(info.Driver.driver_license, info.Driver.driver_name);
			this.driver_info = JsonConvert.SerializeObject(driver_info);
			geofence_id = info.LastData.Geofence.Id;
			toll_station_id = info.LastData.TollStation.Id;
			today_number_speed_violations = info.LastData.NumberOfSpeedViolations;
			is_history = (isHistory ? 1 : 0);
			param_distance = ((info.Config.ParamDistance == 1.0) ? 0.0 : info.Config.ParamDistance);
			processor_model = info.processor_model;
			number_plate = info.NumberPlate ?? string.Empty;
			car_type_name = info.CarTypeName ?? string.Empty;
			transport_type_code = info.TransportType?.Code ?? string.Empty;
			foreach (KeyValuePair<long, DeviceSensor> sensor2 in info.Sensors)
			{
				sensor2.Deconstruct(out key, out var value);
				DeviceSensor sensor = value;
				int input_value = info.GetMeasurementValue(sensor.parameters.parameter_name);
				if (sensor.type_sensor == "fuel")
				{
					if (fuel_levels == null)
					{
						fuel_levels = new List<SensorData>();
					}
					(double? value, double? percent) tuple = sensor.CalculateFuelLevelBySensorValue(input_value);
					double? fuel_level = tuple.value;
					double? percent = tuple.percent;
					SensorData sensorData2 = new SensorData(sensor.id, fuel_level, percent);
					fuel_levels.Add(sensorData2);
				}
				else if (sensor.type_sensor == "temperature")
				{
					if (temperatures == null)
					{
						temperatures = new List<SensorData>();
					}
					double? temperature = sensor.CalculateTemperatureBySensorValue(input_value);
					SensorData sensorData = new SensorData(sensor.id, temperature);
					temperatures.Add(sensorData);
				}
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("ZData convert from DeviceInfo error: " + ex.Message);
		}
	}

	public ZData(MySqlDataReader data, long device_id)
	{
		int timeutc = data.GetInt32Safe("timestamp_utc");
		id = long.Parse(device_id.ToString() + timeutc);
		this.device_id = device_id;
		device_imei = data.GetStringSafe("device_imei");
		username = data.GetStringSafe("username");
		timestamp_utc = timeutc;
		timestamp = DateTimeHelper.UnixTimeStampToDateTime(timestamp_utc).AddHours(7.0);
		updatetime_utc = data.GetInt32Safe("updatetime_utc");
		latitude = data.GetDoubleSafe("latitude");
		longitude = data.GetDoubleSafe("longitude");
		altitude = data.GetInt32Safe("altitude");
		satellites = data.GetInt32Safe("satellites");
		speed = data.GetDoubleSafe("speed");
		direction = data.GetDoubleSafe("direction");
		gsm_signal = data.GetInt32Safe("gsm_signal");
		gsm_level = data.GetInt32Safe("gsm_level");
		input1 = data.GetInt32Safe("input1");
		input2 = data.GetInt32Safe("input2");
		input3 = data.GetInt32Safe("input3");
		input4 = data.GetInt32Safe("input4");
		input5 = data.GetInt32Safe("input5");
		input6 = data.GetInt32Safe("input6");
		input7 = data.GetInt32Safe("input7");
		input8 = data.GetInt32Safe("input8");
		input9 = data.GetInt32Safe("input9");
		input10 = data.GetInt32Safe("input10");
		input11 = data.GetInt32Safe("input11");
		input12 = data.GetInt32Safe("input12");
		input13 = data.GetInt32Safe("input13");
		input14 = data.GetInt32Safe("input14");
		input15 = data.GetInt32Safe("input15");
		odo1 = data.GetDoubleSafe("odo1");
		odo2 = data.GetDoubleSafe("odo2");
		odo3 = data.GetDoubleSafe("odo3");
		odo4 = data.GetDoubleSafe("odo4");
		odo5 = data.GetDoubleSafe("odo5");
		power_out_status = data.GetInt32Safe("power_out_status");
		power_voltage = data.GetDoubleSafe("power_voltage");
		battery_voltage = data.GetDoubleSafe("battery_voltage");
		battery_percent = data.GetDoubleSafe("battery_percent");
		battery_level = data.GetInt32Safe("battery_level");
		battery_ischarged = data.GetInt32Safe("battery_ischarged");
		memory_type = data.GetInt32Safe("memory_type");
		memory_status = data.GetInt32Safe("memory_status");
		device_temperature = data.GetInt32Safe("device_temperature");
		device_uptime = data.GetDoubleSafe("device_uptime");
		status = data.GetInt32Safe("status");
		status_duration = data.GetDoubleSafe("status_duration");
		today_distance = data.GetDoubleSafe("today_distance");
		today_move_duration = data.GetDoubleSafe("today_move_duration");
		today_driving_total = data.GetDoubleSafe("today_driving_total");
		today_driving_current = data.GetDoubleSafe("today_driving_current");
		today_driving_over4h = data.GetInt32Safe("today_driving_over4h");
		input = data.GetInt32Safe("input");
		mileage = data.GetDoubleSafe("mileage");
		geofence_id = data.GetInt32Safe("geofence_id");
		driver_code = data.GetStringSafe("driver_code");
		toll_station_id = data.GetInt64Safe("toll_station_id");
		driver_info = data.GetStringSafe("driver_info");
		today_number_speed_violations = 0;
		param_distance = 1.0;
		is_history = 0;
	}

	public string GetStatusType(double real_speed)
	{
		if (status == 0)
		{
			return "route";
		}
		if (status == 1)
		{
			return "stop";
		}
		if (status == 2)
		{
			return "lost_gps";
		}
		if (status == 3)
		{
			return "lost_gprs";
		}
		return "unknown";
	}
}
