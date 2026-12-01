using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using MySqlConnector;
using Newtonsoft.Json;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.DeviceData;
using VNET_AT_Backend.Models.Others;
using VNET_AT_Backend.Ultils;
using VNET_AT_Backend.Ultils.Helpers;

namespace VNET_AT_Backend.Main;

public class DataPool
{
	public static int package_counter { get; set; } = 0;


	public static int unknown_package_counter { get; set; } = 0;


	public static ConcurrentDictionary<string, int> systemLogInfo { get; set; } = new ConcurrentDictionary<string, int>
	{
		["TCP"] = 0,
		["TCP_UNDEFINED"] = 0,
		["TCP_PARSE_ERROR"] = 0,
		["AITHINGS"] = 0,
		["AITHINGS_UNDEFINED"] = 0,
		["AITHINGS_PARSE_ERROR"] = 0,
		["AITHINGS_HISTORY"] = 0,
		["AITHINGS_HISTORY_ERROR"] = 0,
		["KAFKA"] = 0,
		["KAFKA_UNDEFINED"] = 0,
		["KAFKA_PARSE_ERROR"] = 0,
		["RABBIT"] = 0,
		["RABBIT_UNDEFINED"] = 0,
		["RABBIT_PARSE_ERROR"] = 0,
		["EV04"] = 0,
		["EV04_UNDEFINED"] = 0,
		["EV04_PARSE_ERROR"] = 0,
		["PROTRACK"] = 0,
		["PROTRACK_UNDEFINED"] = 0,
		["PROTRACK_PARSE_ERROR"] = 0,
		["WETRACK"] = 0,
		["WETRACK_UNDEFINED"] = 0,
		["WETRACK_PARSE_ERROR"] = 0,
		["OTHER"] = 0,
		["OTHER_UNDEFINED"] = 0,
		["OTHER_PARSE_ERROR"] = 0,
		["C05"] = 0,
		["C05_UNDEFINED"] = 0,
		["C05_PARSE_ERROR"] = 0,
		["SMBOX"] = 0,
		["SMBOX_UNDEFINED"] = 0,
		["SMBOX_PARSE_ERROR"] = 0
	};


	public static ConcurrentDictionary<long, DeviceInfo> listDevices { get; set; } = new ConcurrentDictionary<long, DeviceInfo>();


	public static ConcurrentDictionary<long, ConcurrentDictionary<long, DeviceInfo>> queueDeviceData { get; set; } = new ConcurrentDictionary<long, ConcurrentDictionary<long, DeviceInfo>>();


	public static ConcurrentDictionary<string, long> deviceImeiMaps { get; set; } = new ConcurrentDictionary<string, long>();


	public static ConcurrentDictionary<string, long> devicePlateMaps { get; set; } = new ConcurrentDictionary<string, long>();


	public static ConcurrentDictionary<long, ConcurrentDictionary<long, DeviceInfo>> queueDeviceHistoryData { get; set; } = new ConcurrentDictionary<long, ConcurrentDictionary<long, DeviceInfo>>();


	public static ConcurrentDictionary<string, Dictionary<long, List<string>>> listMysqlQueries { get; set; } = new ConcurrentDictionary<string, Dictionary<long, List<string>>>();


	public static ConcurrentDictionary<string, DriverModel> driverLogouts { get; set; } = new ConcurrentDictionary<string, DriverModel>();


	public static ConcurrentQueue<DriverViolation> pendingDriverViolations { get; set; } = new ConcurrentQueue<DriverViolation>();


	public static void IncrementLogInfo(string key, int amount = 1)
	{
		systemLogInfo.AddOrUpdate(key, amount, (string _, int current) => current + amount);
	}

	public static void PushDataToQueue(DeviceInfo package)
	{
		if (package.GPS.Latitude != 0.0 && package.GPS.Longitude != 0.0)
		{
			if (!queueDeviceData.ContainsKey(package.Id))
			{
				queueDeviceData[package.Id] = new ConcurrentDictionary<long, DeviceInfo>();
			}
			if (!queueDeviceData[package.Id].ContainsKey(package.TimestampUTC))
			{
				queueDeviceData[package.Id][package.TimestampUTC] = package;
			}
			else
			{
				List<Constants.PackageType> oldPackageTypes = queueDeviceData[package.Id][package.TimestampUTC].PackageTypes;
				foreach (Constants.PackageType oldPackageType in oldPackageTypes)
				{
					if (!package.PackageTypes.Contains(oldPackageType))
					{
						package.PackageTypes.Add(oldPackageType);
					}
				}
				bool oldIsInsertZdata = queueDeviceData[package.Id][package.TimestampUTC].IsInsertZdata;
				bool oldIsUpsertDriverInfo = queueDeviceData[package.Id][package.TimestampUTC].IsUpsertDriverInfo;
				if (oldIsInsertZdata && !package.IsInsertZdata)
				{
					package.IsInsertZdata = oldIsInsertZdata;
				}
				if (oldIsUpsertDriverInfo && !package.IsUpsertDriverInfo)
				{
					package.IsUpsertDriverInfo = oldIsUpsertDriverInfo;
				}
				queueDeviceData[package.Id][package.TimestampUTC] = package;
			}
			if (package.IsLog == 1)
			{
				Logger.PrintLog("PushDataToQueue device `" + package.IMEI + "` timestamp " + package.DateTime.ToString("yyyy-MM-dd HH:mm:ss") + "| PackageTypes = " + JsonConvert.SerializeObject(package.PackageTypes.Select((Constants.PackageType a) => a.ToString())) + "| IsSaveZdata = " + package.IsInsertZdata, ConsoleColor.Green);
			}
		}
		else if (package.IsLog == 1)
		{
			Console.WriteLine("PushDataToQueue package of IMEI `" + package.IMEI + " ` ignore with lat or lon = 0");
		}
	}

	public static Dictionary<long, List<DeviceInfo>> TakeQueueDeviceData()
	{
		Dictionary<long, List<DeviceInfo>> deviceDatas = new Dictionary<long, List<DeviceInfo>>();
		try
		{
			List<long> device_ids = queueDeviceData.Keys.ToList();
			foreach (long device_id in device_ids)
			{
				ConcurrentDictionary<long, DeviceInfo> deviceData;
				bool status = queueDeviceData.TryRemove(device_id, out deviceData);
				if (status && deviceData != null && deviceData.Count > 0)
				{
					deviceDatas[device_id] = deviceData.Values.ToList();
				}
				if (!status)
				{
					Logger.PrintError("TakeQueueDeviceData failed to remove device_id = " + device_id + " from queueDeviceData, maybe it has been removed by another thread?");
				}
			}
		}
		catch (Exception ex)
		{
			Program.WriteLine("> TakeQueueDeviceData throw error message: " + ex.Message);
		}
		return deviceDatas;
	}

	public static List<string> TakeDeviceQueryNeedtoUpdate()
	{
		List<string> rows = new List<string>();
		List<DeviceInfo> devices = listDevices.Values.ToList();
		for (int i = 0; i < devices.Count; i++)
		{
			DeviceInfo device = devices[i];
			if (device.need_to_update && device.TimestampUTC != 0L && device.UpdateTimeUTC != 0L && device.GPS.Latitude != 0.0 && device.GPS.Longitude != 0.0)
			{
				rows.Add(device.BuildSQLLastDataRowQuery());
				device.need_to_update = false;
			}
		}
		return rows;
	}

	public static DriverUpdateModel TakeDriverUpdateModel()
	{
		List<ZDriver> zdrivers = new List<ZDriver>();
		List<string> rows = new List<string>();
		List<DriverModel> drivers = driverLogouts.Values.ToList();
		for (int i = 0; i < drivers.Count; i++)
		{
			DriverModel driver = drivers[i];
			if (driver.need_to_update)
			{
				rows.Add(driver.ToSQLInsertRow());
				zdrivers.AddRange(driver.zdrivers);
				driver.zdrivers.Clear();
				driver.need_to_update = false;
			}
		}
		return new DriverUpdateModel(rows, zdrivers);
	}

	public static List<DriverViolation> TakeDriverViolations()
	{
		List<DriverViolation> result = new List<DriverViolation>();
		DriverViolation doc;
		while (pendingDriverViolations.TryDequeue(out doc))
		{
			result.Add(doc);
		}
		return result;
	}

	public static Dictionary<string, List<string>> TakeMysqlQueryFromQueue()
	{
		lock (listMysqlQueries)
		{
			Dictionary<string, List<string>> queries = new Dictionary<string, List<string>>();
			foreach (string type in listMysqlQueries.Keys)
			{
				if (!queries.ContainsKey(type))
				{
					queries[type] = new List<string>();
				}
				foreach (long device_id in listMysqlQueries[type].Keys)
				{
					foreach (string query in listMysqlQueries[type][device_id])
					{
						queries[type].Add(query + ";");
					}
				}
				listMysqlQueries[type].Clear();
			}
			return queries;
		}
	}

	public static void LoadDeviceFromDB()
	{
		listDevices.Clear();
		using (MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
		{
			connection.Open();
			string cmd2 = DeviceInfo.SELECT_QUERY;
			using MySqlDataReader mySqlDataReader = new MySqlCommand(cmd2, connection).ExecuteReader();
			while (mySqlDataReader.Read())
			{
				DeviceInfo point = new DeviceInfo(mySqlDataReader);
				if (point.Valid)
				{
					listDevices[point.Id] = point;
					if (!string.IsNullOrEmpty(point.IMEI))
					{
						deviceImeiMaps[point.IMEI] = point.Id;
					}
					if (!string.IsNullOrEmpty(point.NumberPlate))
					{
						devicePlateMaps[point.NumberPlate] = point.Id;
					}
				}
			}
		}
		using (MySqlConnection mySqlConnection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
		{
			mySqlConnection.Open();
			string cmd3 = $"SELECT * FROM tbl_lastdata_topgps;";
			using MySqlDataReader mySqlDataReader2 = new MySqlCommand(cmd3, mySqlConnection).ExecuteReader();
			while (mySqlDataReader2.Read())
			{
				long device_id = (mySqlDataReader2.IsDBNull("device_id") ? 0 : mySqlDataReader2.GetInt64("device_id"));
				if (device_id == 0L || !listDevices.ContainsKey(device_id))
				{
					continue;
				}
				DeviceInfo device = listDevices[device_id];
				device.TimestampUTC = (mySqlDataReader2.IsDBNull("timestamp_utc") ? 0 : mySqlDataReader2.GetInt64("timestamp_utc"));
				device.UpdateTimeUTC = (mySqlDataReader2.IsDBNull("updatetime_utc") ? 0 : mySqlDataReader2.GetInt64("updatetime_utc"));
				device.DateTime = DateTimeHelper.UnixTimeStampToDateTime(device.TimestampUTC).AddHours(7.0);
				device.Date = device.DateTime.ToString("ddMMyy");
				device.Date = MF.FixDateMonth00Error(device.Date);
				device.Time = device.DateTime.ToString("HHmmss");
				device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
				device.GPS.Latitude = (mySqlDataReader2.IsDBNull("latitude") ? 0.0 : mySqlDataReader2.GetDouble("latitude"));
				device.GPS.Longitude = (mySqlDataReader2.IsDBNull("longitude") ? 0.0 : mySqlDataReader2.GetDouble("longitude"));
				device.GPS.Altitude = ((!mySqlDataReader2.IsDBNull("altitude")) ? mySqlDataReader2.GetInt32("altitude") : 0);
				device.GPS.Mileage = (mySqlDataReader2.IsDBNull("mileage") ? 0.0 : mySqlDataReader2.GetDouble("mileage"));
				device.GPS.Speed = (mySqlDataReader2.IsDBNull("speed") ? 0.0 : mySqlDataReader2.GetDouble("speed"));
				device.Speed.HistorySpeed = (mySqlDataReader2.IsDBNull("history_speed") ? string.Empty : mySqlDataReader2.GetString("history_speed"));
				if (!string.IsNullOrEmpty(mySqlDataReader2["direction"].ToString()))
				{
					device.General.Direction = ((!mySqlDataReader2.IsDBNull("direction")) ? mySqlDataReader2.GetInt32("direction") : 0);
					device.GPS.Heading = ((!mySqlDataReader2.IsDBNull("direction")) ? mySqlDataReader2.GetInt32("direction") : 0);
				}
				device.GPS.Address = mySqlDataReader2["address"].ToString();
				if (!string.IsNullOrEmpty(mySqlDataReader2["obd_info"].ToString()))
				{
					device.Utilities.Obd = JsonConvert.DeserializeObject<OBDModel>(mySqlDataReader2["obd_info"].ToString());
				}
				device.General.Satellite = ((!mySqlDataReader2.IsDBNull("satellites")) ? mySqlDataReader2.GetInt32("satellites") : 0);
				if (!string.IsNullOrEmpty(mySqlDataReader2["gsm_signal"].ToString()))
				{
					device.General.GSMSignal = ((!mySqlDataReader2.IsDBNull("gsm_signal")) ? mySqlDataReader2.GetInt32("gsm_signal") : 0);
				}
				if (!string.IsNullOrEmpty(mySqlDataReader2["gsm_level"].ToString()))
				{
					device.General.GsmLevel = ((!mySqlDataReader2.IsDBNull("gsm_level")) ? mySqlDataReader2.GetInt32("gsm_level") : 0);
				}
				device.General.PowerVol = (mySqlDataReader2.IsDBNull("power_voltage") ? 0.0 : mySqlDataReader2.GetDouble("power_voltage"));
				device.General.BatteryVol = (mySqlDataReader2.IsDBNull("battery_voltage") ? 0.0 : mySqlDataReader2.GetDouble("battery_voltage"));
				if (!string.IsNullOrEmpty(mySqlDataReader2["battery_level"].ToString()))
				{
					device.General.BatteryLevel = ((!mySqlDataReader2.IsDBNull("battery_level")) ? mySqlDataReader2.GetInt32("battery_level") : 0);
				}
				if (!string.IsNullOrEmpty(mySqlDataReader2["battery_ischarged"].ToString()))
				{
					device.General.BatteryIsCharged = Convert.ToInt32(mySqlDataReader2["battery_ischarged"].ToString()) == 1;
				}
				device.General.BatteryPercent = (mySqlDataReader2.IsDBNull("battery_percent") ? 0.0 : mySqlDataReader2.GetDouble("battery_percent"));
				if (!string.IsNullOrEmpty(mySqlDataReader2["memory_type"].ToString()))
				{
					device.General.MemoryType = ((!mySqlDataReader2.IsDBNull("memory_type")) ? mySqlDataReader2.GetInt32("memory_type") : 0);
				}
				if (!string.IsNullOrEmpty(mySqlDataReader2["memory_status"].ToString()))
				{
					device.General.MemoryStatus = ((!mySqlDataReader2.IsDBNull("memory_status")) ? mySqlDataReader2.GetInt32("memory_status") : 0);
				}
				if (!string.IsNullOrEmpty(mySqlDataReader2["device_temperature"].ToString()))
				{
					device.General.Temperature = ((!mySqlDataReader2.IsDBNull("device_temperature")) ? mySqlDataReader2.GetInt32("device_temperature") : 0);
				}
				device.General.Uptime = (mySqlDataReader2.IsDBNull("device_uptime") ? 0.0 : mySqlDataReader2.GetDouble("device_uptime"));
				if (!string.IsNullOrEmpty(mySqlDataReader2["status"].ToString()))
				{
					device.General.Status = (Constants.DevStatus)Convert.ToInt32(mySqlDataReader2["status"].ToString());
				}
				else
				{
					device.General.Status = Constants.DevStatus.LOST_GPRS;
				}
				device.NoGPS = device.General.Status == Constants.DevStatus.LOST_GPS;
				device.LastData.Id = mySqlDataReader2.GetInt64("id");
				device.LastData.TimestampUpdateUTC = (mySqlDataReader2.IsDBNull("updatetime_utc") ? 0 : mySqlDataReader2.GetInt64("updatetime_utc"));
				device.LastData.Mileage = (mySqlDataReader2.IsDBNull("mileage") ? 0.0 : mySqlDataReader2.GetDouble("mileage"));
				device.LastData.Geofence.Id = ((!mySqlDataReader2.IsDBNull("geofence_id")) ? mySqlDataReader2.GetInt32("geofence_id") : 0);
				device.LastData.StatusDuration = (mySqlDataReader2.IsDBNull("status_duration") ? 0.0 : mySqlDataReader2.GetDouble("status_duration"));
				device.LastData.TodayDistance = (mySqlDataReader2.IsDBNull("today_distance") ? 0.0 : mySqlDataReader2.GetDouble("today_distance"));
				device.LastData.TodayMoving = (mySqlDataReader2.IsDBNull("today_move_duration") ? 0.0 : mySqlDataReader2.GetDouble("today_move_duration"));
				device.LastData.TodayEngineOn = ((!mySqlDataReader2.IsDBNull("today_engine_on")) ? mySqlDataReader2.GetInt32("today_engine_on") : 0);
				device.LastData.TodayEngineOnStop = ((!mySqlDataReader2.IsDBNull("today_engine_on_stop")) ? mySqlDataReader2.GetInt32("today_engine_on_stop") : 0);
				device.LastData.StartStatusTS = (mySqlDataReader2.IsDBNull("start_status_ts") ? 0 : mySqlDataReader2.GetInt64("start_status_ts"));
				device.LastData.StartEngineOnStopTS = (mySqlDataReader2.IsDBNull("start_engine_on_stop_ts") ? 0 : mySqlDataReader2.GetInt64("start_engine_on_stop_ts"));
				device.LastData.NumberOfStopTime = ((!mySqlDataReader2.IsDBNull("today_stop_count")) ? mySqlDataReader2.GetInt32("today_stop_count") : 0);
				device.LastData.NumberOfSpeedViolations = ((!mySqlDataReader2.IsDBNull("today_number_speed_violations")) ? mySqlDataReader2.GetInt32("today_number_speed_violations") : 0);
				device.Driver.driver_license = (mySqlDataReader2.IsDBNull("drivercode") ? string.Empty : mySqlDataReader2.GetString("drivercode"));
				device.Driver.driver_name = (mySqlDataReader2.IsDBNull("driver_name") ? string.Empty : mySqlDataReader2.GetString("driver_name"));
				device.Driver.previous_driver_license = (mySqlDataReader2.IsDBNull("pre_drivercode") ? string.Empty : mySqlDataReader2.GetString("pre_drivercode"));
				device.Driver.rfid_tag = (mySqlDataReader2.IsDBNull("rfid_tag") ? string.Empty : mySqlDataReader2.GetString("rfid_tag"));
				if (!string.IsNullOrEmpty(device.Driver.driver_license))
				{
					device.Driver.lasttime_driving_utc = (mySqlDataReader2.IsDBNull("last_time_driving") ? 0 : mySqlDataReader2.GetInt64("last_time_driving"));
					device.Driver.current_driving_time = (mySqlDataReader2.IsDBNull("today_driving_current") ? 0m : ((decimal)mySqlDataReader2.GetDouble("today_driving_current")));
					device.Driver.today_drivingover4h_no = ((!mySqlDataReader2.IsDBNull("today_driving_over4h")) ? mySqlDataReader2.GetInt32("today_driving_over4h") : 0);
					if (device.Driver.current_driving_time * 60m > (decimal)Constants.MAX_ALLOW_DRIVING_CONTINUS_TIME)
					{
						device.Driver.is_driving_over4h = 1;
						device.Driver.today_drivingover4h_time = device.Driver.current_driving_time - (decimal)(Constants.MAX_ALLOW_DRIVING_CONTINUS_TIME / 60);
					}
					device.Driver.week_driving_time = (mySqlDataReader2.IsDBNull("week_driving_total") ? 0m : ((decimal)mySqlDataReader2.GetDouble("week_driving_total")));
					device.Driver.today_driving_time = (mySqlDataReader2.IsDBNull("today_driving_total") ? 0m : ((decimal)mySqlDataReader2.GetDouble("today_driving_total")));
				}
				string inputJs = (mySqlDataReader2.IsDBNull("input_js") ? "{}" : mySqlDataReader2.GetString("input_js"));
				device.General.InputObj = JsonConvert.DeserializeObject<InputState>(inputJs);
				device.General.Input = ((!mySqlDataReader2.IsDBNull("input")) ? mySqlDataReader2.GetInt32("input") : 0);
				device.Measurement.Input1 = ((!mySqlDataReader2.IsDBNull("input1")) ? mySqlDataReader2.GetInt32("input1") : 0);
				device.Measurement.Input2 = ((!mySqlDataReader2.IsDBNull("input2")) ? mySqlDataReader2.GetInt32("input2") : 0);
				device.Measurement.Input3 = ((!mySqlDataReader2.IsDBNull("input3")) ? mySqlDataReader2.GetInt32("input3") : 0);
				device.Measurement.Input4 = ((!mySqlDataReader2.IsDBNull("input4")) ? mySqlDataReader2.GetInt32("input4") : 0);
				device.Measurement.Input5 = ((!mySqlDataReader2.IsDBNull("input5")) ? mySqlDataReader2.GetInt32("input5") : 0);
				device.Measurement.Input6 = ((!mySqlDataReader2.IsDBNull("input6")) ? mySqlDataReader2.GetInt32("input6") : 0);
				device.Measurement.Input7 = ((!mySqlDataReader2.IsDBNull("input7")) ? mySqlDataReader2.GetInt32("input7") : 0);
				device.Measurement.Input8 = ((!mySqlDataReader2.IsDBNull("input8")) ? mySqlDataReader2.GetInt32("input8") : 0);
				device.Measurement.Input9 = ((!mySqlDataReader2.IsDBNull("input9")) ? mySqlDataReader2.GetInt32("input9") : 0);
				device.Measurement.Input10 = ((!mySqlDataReader2.IsDBNull("input10")) ? mySqlDataReader2.GetInt32("input10") : 0);
				device.Measurement.Input11 = ((!mySqlDataReader2.IsDBNull("input11")) ? mySqlDataReader2.GetInt32("input11") : 0);
				device.Measurement.Input12 = ((!mySqlDataReader2.IsDBNull("input12")) ? mySqlDataReader2.GetInt32("input12") : 0);
				device.Measurement.Input13 = ((!mySqlDataReader2.IsDBNull("input13")) ? mySqlDataReader2.GetInt32("input13") : 0);
				device.Measurement.Input14 = ((!mySqlDataReader2.IsDBNull("input14")) ? mySqlDataReader2.GetInt32("input14") : 0);
				device.Measurement.Input15 = ((!mySqlDataReader2.IsDBNull("input15")) ? mySqlDataReader2.GetInt32("input15") : 0);
				device.Measurement.Odo1 = (mySqlDataReader2.IsDBNull("odo1") ? 0.0 : mySqlDataReader2.GetDouble("odo1"));
				device.Measurement.Odo2 = (mySqlDataReader2.IsDBNull("odo2") ? 0.0 : mySqlDataReader2.GetDouble("odo2"));
				device.Measurement.Odo3 = (mySqlDataReader2.IsDBNull("odo3") ? 0.0 : mySqlDataReader2.GetDouble("odo3"));
				device.Measurement.Odo4 = (mySqlDataReader2.IsDBNull("odo4") ? 0.0 : mySqlDataReader2.GetDouble("odo4"));
				device.Measurement.Odo5 = (mySqlDataReader2.IsDBNull("odo5") ? 0.0 : mySqlDataReader2.GetDouble("odo5"));
				device.ValidMeasurement.Input1 = device.Measurement.Input1;
				device.ValidMeasurement.Input2 = device.Measurement.Input2;
				device.ValidMeasurement.Input3 = device.Measurement.Input3;
				device.ValidMeasurement.Input4 = device.Measurement.Input4;
				device.ValidMeasurement.Input5 = device.Measurement.Input5;
				device.ValidMeasurement.Input6 = device.Measurement.Input6;
				device.ValidMeasurement.Input7 = device.Measurement.Input7;
				device.ValidMeasurement.Input8 = device.Measurement.Input8;
				device.HistoryTransfering = ((!mySqlDataReader2.IsDBNull("history_transfering")) ? mySqlDataReader2.GetInt32("history_transfering") : 0);
				device.need_firmware_update = ((!mySqlDataReader2.IsDBNull("need_firmware_update")) ? mySqlDataReader2.GetInt32("need_firmware_update") : 0);
				long lastRecalculateTodayStatsUtc = (mySqlDataReader2.IsDBNull("last_recalculate_today_stats") ? 0 : mySqlDataReader2.GetInt64("last_recalculate_today_stats"));
				device.LastData.LastRecalculateTodayStats = ((lastRecalculateTodayStatsUtc > 0) ? new DateTime?(DateTimeOffset.FromUnixTimeSeconds(lastRecalculateTodayStatsUtc).UtcDateTime.AddHours(7.0)) : null);
			}
		}
		using (MySqlConnection mySqlConnection2 = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
		{
			mySqlConnection2.Open();
			string cmd = $"SELECT * FROM tbl_sensors;";
			using MySqlDataReader data = new MySqlCommand(cmd, mySqlConnection2).ExecuteReader();
			while (data.Read())
			{
				DeviceSensor sensor = new DeviceSensor(data);
				if (sensor.device_id != 0L && listDevices.ContainsKey(sensor.device_id))
				{
					listDevices[sensor.device_id].Sensors[sensor.id] = sensor;
				}
			}
		}
		Console.WriteLine("LoadDeviceFromDB done with total " + listDevices.Count + " devices");
	}

	public static (List<DeviceInfo> newDevices, List<DeviceInfo> updatedDevices) SyncDeviceInfoWithDatabase()
	{
		Dictionary<long, DateTime> dbDevices = new Dictionary<long, DateTime>();
		using (MySqlConnection mySqlConnection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
		{
			mySqlConnection.Open();
			string cmd4 = "SELECT id, updated_at FROM tbl_devices;";
			using MySqlDataReader mySqlDataReader = new MySqlCommand(cmd4, mySqlConnection).ExecuteReader();
			while (mySqlDataReader.Read())
			{
				long device_id2 = mySqlDataReader.GetInt64("id");
				DateTime updated_at = (mySqlDataReader.IsDBNull(mySqlDataReader.GetOrdinal("updated_at")) ? DateTime.MinValue : mySqlDataReader.GetDateTime("updated_at"));
				dbDevices[device_id2] = updated_at;
			}
		}
		HashSet<long> cacheDeviceIds = listDevices.Keys.ToHashSet();
		HashSet<long> newDeviceIds = new HashSet<long>();
		HashSet<long> updateDeviceIds = new HashSet<long>();
		HashSet<long> deleteDeviceIds = new HashSet<long>();
		foreach (KeyValuePair<long, DateTime> kvp2 in dbDevices)
		{
			long deviceId = kvp2.Key;
			DateTime dbUpdatedAt = kvp2.Value;
			if (!cacheDeviceIds.Contains(deviceId))
			{
				newDeviceIds.Add(deviceId);
				continue;
			}
			DeviceInfo cacheDevice = listDevices[deviceId];
			if (dbUpdatedAt > cacheDevice.UpdatedAt)
			{
				updateDeviceIds.Add(deviceId);
			}
		}
		foreach (long cacheDeviceId in cacheDeviceIds)
		{
			if (!dbDevices.ContainsKey(cacheDeviceId))
			{
				deleteDeviceIds.Add(cacheDeviceId);
			}
		}
		List<DeviceInfo> newDevicesList = new List<DeviceInfo>();
		if (newDeviceIds.Count > 0)
		{
			using MySqlConnection mySqlConnection2 = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			mySqlConnection2.Open();
			string cmd3 = string.Format("{0} WHERE a.id IN ({1});", DeviceInfo.SELECT_QUERY, string.Join(",", newDeviceIds));
			using MySqlDataReader mySqlDataReader2 = new MySqlCommand(cmd3, mySqlConnection2).ExecuteReader();
			while (mySqlDataReader2.Read())
			{
				DeviceInfo newDevice = new DeviceInfo(mySqlDataReader2);
				if (newDevice.Valid)
				{
					listDevices[newDevice.Id] = newDevice;
					if (!string.IsNullOrEmpty(newDevice.IMEI))
					{
						deviceImeiMaps[newDevice.IMEI] = newDevice.Id;
					}
					if (!string.IsNullOrEmpty(newDevice.NumberPlate))
					{
						devicePlateMaps[newDevice.NumberPlate] = newDevice.Id;
					}
					string logMessage3 = $"Load NEW device with Id = {newDevice.Id}, IMEI = `{newDevice.IMEI}`, NumberPlate = `{newDevice.NumberPlate}` is added to cache from DB";
					Logger.PrintLog(logMessage3, ConsoleColor.Green);
					newDevicesList.Add(newDevice);
				}
			}
		}
		List<DeviceInfo> updatedDevicesList = new List<DeviceInfo>();
		long value;
		if (updateDeviceIds.Count > 0)
		{
			using MySqlConnection mySqlConnection3 = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			mySqlConnection3.Open();
			string cmd2 = string.Format("{0} WHERE a.id IN ({1});", DeviceInfo.SELECT_QUERY, string.Join(",", updateDeviceIds));
			using MySqlDataReader mySqlDataReader3 = new MySqlCommand(cmd2, mySqlConnection3).ExecuteReader();
			while (mySqlDataReader3.Read())
			{
				DeviceInfo updateDevice = new DeviceInfo(mySqlDataReader3);
				if (!updateDevice.Valid)
				{
					continue;
				}
				DeviceInfo device = listDevices[updateDevice.Id];
				lock (device)
				{
					device.Name = updateDevice.Name;
					if (device.IMEI != updateDevice.IMEI)
					{
						string logMessage2 = $"Device with Id = {device.Id} has IMEI changed from `{device.IMEI}` to `{updateDevice.IMEI}`\r\n";
						if (!string.IsNullOrEmpty(updateDevice.IMEI))
						{
							logMessage2 += $"Update DataPool.deviceImeiMaps with IMEI `{updateDevice.IMEI}` => deviceId {device.Id}";
							deviceImeiMaps[updateDevice.IMEI] = device.Id;
						}
						else
						{
							List<string> imeiToRemove = (from kvp in deviceImeiMaps
								where kvp.Value == device.Id
								select kvp.Key).ToList();
							logMessage2 += $"New IMEI is Empty or null, so remove all IMEI map of deviceId {device.Id} from deviceImeiMaps, IMEIs remove: {string.Join(",", imeiToRemove)}";
							foreach (string imei2 in imeiToRemove)
							{
								deviceImeiMaps.TryRemove(imei2, out value);
							}
						}
						Logger.PrintLog(logMessage2, ConsoleColor.Yellow);
						device.IMEI = updateDevice.IMEI;
					}
					if (device.NumberPlate != updateDevice.NumberPlate)
					{
						string logMessage = $"Device with Id = {device.Id} has NumberPlate changed from `{device.NumberPlate}` to `{updateDevice.NumberPlate}`\r\n";
						if (!string.IsNullOrEmpty(updateDevice.NumberPlate))
						{
							logMessage += $"Update DataPool.devicePlateMaps with NumberPlate `{updateDevice.NumberPlate}` => deviceId {device.Id}";
							devicePlateMaps[updateDevice.NumberPlate] = device.Id;
						}
						else
						{
							List<string> plateToRemove = (from kvp in devicePlateMaps
								where kvp.Value == device.Id
								select kvp.Key).ToList();
							logMessage += $"New NumberPlate is Empty or null, so remove all NumberPlate map of deviceId {device.Id} from devicePlateMaps, NumberPlates remove: {string.Join(",", plateToRemove)}";
							foreach (string plate2 in plateToRemove)
							{
								devicePlateMaps.TryRemove(plate2, out value);
							}
						}
						Logger.PrintLog(logMessage, ConsoleColor.Yellow);
						device.NumberPlate = updateDevice.NumberPlate;
					}
					device.DevType = updateDevice.DevType;
					device.Utilities.Obd.VinNumber = updateDevice.Utilities.Obd.VinNumber;
					device.Simno = updateDevice.Simno;
					device.TransportType = updateDevice.TransportType;
					device.UpdatedAt = updateDevice.UpdatedAt;
					device.Model = updateDevice.Model;
					device.DevTypeName = updateDevice.DevTypeName;
					device.Protocol = updateDevice.Protocol;
					device.CarTypeName = updateDevice.CarTypeName;
					device.IconName = updateDevice.IconName;
					device.ActiveDate = updateDevice.ActiveDate;
					device.ActiveExpire = updateDevice.ActiveExpire;
					device.NextPayTime = updateDevice.NextPayTime;
					device.Active = updateDevice.Active;
					if (device.is_changed_storageid != 1)
					{
						device.StorageId = updateDevice.StorageId;
					}
					device.IsLog = updateDevice.IsLog;
					device.UseLastValidSensor = updateDevice.UseLastValidSensor;
					device.DefaultDriverCode = updateDevice.DefaultDriverCode;
					device.DefaultDriverName = updateDevice.DefaultDriverName;
					device.Config = updateDevice.Config;
					device.NumberPlateProcessed = updateDevice.NumberPlateProcessed;
					device.User.UserName = updateDevice.User.UserName;
					device.AlertSummary = updateDevice.AlertSummary;
				}
				string[] obj = new string[5] { "Update device state from DB with Id = ", null, null, null, null };
				value = device.Id;
				obj[1] = value.ToString();
				obj[2] = " and IMEI = `";
				obj[3] = device.IMEI;
				obj[4] = "`";
				Logger.PrintLog(string.Concat(obj), ConsoleColor.Green);
				updatedDevicesList.Add(device);
			}
		}
		List<long> deviceIdsNeedSensors = newDeviceIds.Union(updateDeviceIds).ToList();
		if (deviceIdsNeedSensors.Count > 0)
		{
			using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			connection.Open();
			string cmd = string.Format("SELECT * FROM tbl_sensors WHERE device_id IN ({0});", string.Join(",", deviceIdsNeedSensors));
			using MySqlDataReader data = new MySqlCommand(cmd, connection).ExecuteReader();
			while (data.Read())
			{
				DeviceSensor sensor = new DeviceSensor(data);
				if (sensor.device_id != 0L && listDevices.ContainsKey(sensor.device_id))
				{
					listDevices[sensor.device_id].Sensors[sensor.id] = sensor;
				}
			}
		}
		if (deleteDeviceIds.Count > 0 && deleteDeviceIds.Count < 50)
		{
			foreach (long device_id in deleteDeviceIds)
			{
				if (!listDevices.TryRemove(device_id, out DeviceInfo removedDevice))
				{
					continue;
				}
				List<string> imeisToRemove = (from kvp in deviceImeiMaps
					where kvp.Value == device_id
					select kvp.Key).ToList();
				foreach (string imei in imeisToRemove)
				{
					deviceImeiMaps.TryRemove(imei, out value);
				}
				List<string> platesToRemove = (from kvp in devicePlateMaps
					where kvp.Value == device_id
					select kvp.Key).ToList();
				foreach (string plate in platesToRemove)
				{
					devicePlateMaps.TryRemove(plate, out value);
				}
				string[] obj2 = new string[5] { "Remove device with Id = ", null, null, null, null };
				value = removedDevice.Id;
				obj2[1] = value.ToString();
				obj2[2] = " and IMEI = `";
				obj2[3] = removedDevice.IMEI;
				obj2[4] = "` as it no longer exists in DB";
				Logger.PrintLog(string.Concat(obj2), ConsoleColor.Yellow);
			}
		}
		else if (deleteDeviceIds.Count >= 50)
		{
			Logger.PrintError($"Too many devices to remove, skipping removal. Total detect deleted device is {deleteDeviceIds.Count}");
		}
		return (newDevicesList, updatedDevicesList);
	}

	public static void LoadDriverLogoutFromDB()
	{
		driverLogouts.Clear();
		using (MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
		{
			connection.Open();
			string cmd = $"SELECT * FROM tbl_driver_logout;";
			using MySqlDataReader data = new MySqlCommand(cmd, connection).ExecuteReader();
			while (data.Read())
			{
				DriverModel driverLogout = new DriverModel(data);
				driverLogouts[driverLogout.driver_license] = driverLogout;
			}
		}
		Console.WriteLine("LoadDriverLogoutFromDB done with total " + driverLogouts.Count + " drivers");
	}

	public static void PushHistoryDataToQueue(DeviceInfo package)
	{
		if (package.GPS.Latitude == 0.0 || package.GPS.Longitude == 0.0)
		{
			return;
		}
		if (!queueDeviceHistoryData.ContainsKey(package.Id))
		{
			queueDeviceHistoryData[package.Id] = new ConcurrentDictionary<long, DeviceInfo>();
		}
		ConcurrentDictionary<long, DeviceInfo> inner = queueDeviceHistoryData[package.Id];
		if (!inner.ContainsKey(package.TimestampUTC))
		{
			inner[package.TimestampUTC] = package;
			return;
		}
		List<Constants.PackageType> oldPackageTypes = inner[package.TimestampUTC].PackageTypes;
		foreach (Constants.PackageType oldPackageType in oldPackageTypes)
		{
			if (!package.PackageTypes.Contains(oldPackageType))
			{
				package.PackageTypes.Add(oldPackageType);
			}
		}
		bool oldIsInsertZdata = inner[package.TimestampUTC].IsInsertZdata;
		bool oldIsUpsertDriverInfo = inner[package.TimestampUTC].IsUpsertDriverInfo;
		if (oldIsInsertZdata && !package.IsInsertZdata)
		{
			package.IsInsertZdata = oldIsInsertZdata;
		}
		if (oldIsUpsertDriverInfo && !package.IsUpsertDriverInfo)
		{
			package.IsUpsertDriverInfo = oldIsUpsertDriverInfo;
		}
		inner[package.TimestampUTC] = package;
	}

	public static Dictionary<long, List<DeviceInfo>> TakeQueueDeviceHistoryData()
	{
		Dictionary<long, List<DeviceInfo>> deviceDatas = new Dictionary<long, List<DeviceInfo>>();
		lock (queueDeviceHistoryData)
		{
			try
			{
				List<long> device_ids = queueDeviceHistoryData.Keys.ToList();
				foreach (long device_id in device_ids)
				{
					ConcurrentDictionary<long, DeviceInfo> existing;
					if (queueDeviceHistoryData.TryRemove(device_id, out ConcurrentDictionary<long, DeviceInfo> deviceMap) && deviceMap != null && deviceMap.Count > 0)
					{
						deviceDatas[device_id] = deviceMap.Values.ToList();
					}
					else if (queueDeviceHistoryData.TryGetValue(device_id, out existing) && existing != null && existing.Count > 0)
					{
						deviceDatas[device_id] = existing.Values.ToList();
						existing.Clear();
					}
				}
			}
			catch (Exception ex)
			{
				Program.WriteLine("> TakeQueueDeviceData throw error message: " + ex.Message);
			}
		}
		return deviceDatas;
	}

	public static void PushMysqlQueryToQueue(string type, long device_id, string query)
	{
		if (!string.IsNullOrEmpty(type) && !string.IsNullOrEmpty(query) && device_id != 0L)
		{
			if (!listMysqlQueries.ContainsKey(type))
			{
				listMysqlQueries[type] = new Dictionary<long, List<string>>();
			}
			if (!listMysqlQueries[type].ContainsKey(device_id))
			{
				listMysqlQueries[type][device_id] = new List<string>();
			}
			if (!listMysqlQueries[type][device_id].Contains(query))
			{
				listMysqlQueries[type][device_id].Add(query);
			}
		}
	}

	public static int GetRecentlyRecalculatedDeviceCount()
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		return listDevices.Values.Count((DeviceInfo a) => a.LastData.LastRecalculateTodayStats.HasValue && (gmt7Now - a.LastData.LastRecalculateTodayStats.Value).TotalHours < 1.0);
	}
}
