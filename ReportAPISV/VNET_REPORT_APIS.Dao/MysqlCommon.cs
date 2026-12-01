using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text;
using MySqlConnector;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Models;
using VNET_REPORT_APIS.Models.DeviceData;
using VNET_REPORT_APIS.Models.Others;
using VNET_REPORT_APIS.Models.ReportModel;

namespace VNET_REPORT_APIS.Dao;

public class MysqlCommon
{
	public static void MigrateCreateTableDB()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected O, but got Unknown
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			MySqlTransaction myTrans = connection.BeginTransaction();
			MySqlCommand command = new MySqlCommand();
			command.Connection = connection;
			command.Transaction = myTrans;
			((DbCommand)(object)command).CommandType = CommandType.Text;
			try
			{
				((DbTransaction)(object)myTrans).Commit();
			}
			catch (Exception ex)
			{
				Console.WriteLine("FUNC: MigrateCreateTableDB Error -> " + ex.Message);
			}
		}
		finally
		{
			((IDisposable)connection)?.Dispose();
		}
	}

	public static void MigrateAlterTableDB()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Expected O, but got Unknown
		string[] cmdList = new string[0];
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			MySqlTransaction myTrans = connection.BeginTransaction();
			MySqlCommand command = new MySqlCommand();
			command.Connection = connection;
			command.Transaction = myTrans;
			((DbCommand)(object)command).CommandType = CommandType.Text;
			string[] array = cmdList;
			foreach (string cmd in array)
			{
				try
				{
					((DbCommand)(object)command).CommandText = cmd;
					((DbCommand)(object)command).ExecuteNonQuery();
				}
				catch (Exception ex)
				{
					Console.WriteLine("FUNC: MigrateAlterTableDB Error -> " + ex.Message);
				}
			}
			try
			{
				((DbTransaction)(object)myTrans).Commit();
			}
			catch (Exception ex2)
			{
				Console.WriteLine("FUNC: MigrateAlterTableDB Error -> " + ex2.Message);
			}
		}
		finally
		{
			((IDisposable)connection)?.Dispose();
		}
	}

	public static List<DeviceInfo> GetListDeviceByUsername(string username)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Expected O, but got Unknown
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<long, DeviceInfo> rs = new Dictionary<long, DeviceInfo>();
		MySqlConnection connection2 = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection2).Open();
			List<long> device_ids = VitriotoUser.GetDeviceIds(username);
			if (device_ids.Count == 0)
			{
				return rs.Values.ToList();
			}
			string cmd2 = string.Format("SELECT a.*, c.protocol as protocol_name,c.name as model_name, d.limit_speed as limit_speed,d.toll_station_type, d.qcvn_code as transport_qcvn_code,d.typenamevi,d.typenameen,b.name as business_unit,p.pro_name, b.device_sorts\r\n                    FROM tbl_devices a \r\n                    LEFT JOIN tbl_users b ON a.username = b.username \r\n                    LEFT JOIN tbl_dev_type c ON c.id = a.devtype \r\n                    LEFT JOIN tbl_car_type d ON d.id = a.cartype \r\n                    LEFT JOIN tbl_province p on a.pro_id_qcvn31 = p.pro_id \r\n                    WHERE a.id IN ({0})\r\n                    ORDER BY a.sort_order DESC;\r\n                    ", string.Join(",", device_ids));
			MySqlDataReader data2 = new MySqlCommand(cmd2, connection2).ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data2).Read())
				{
					DeviceInfo point = new DeviceInfo(data2);
					rs[point.Id] = point;
				}
			}
			finally
			{
				((IDisposable)data2)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)connection2)?.Dispose();
		}
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = $"SELECT * FROM tbl_lastdata_topgps where username = '{username}';";
			MySqlDataReader data = new MySqlCommand(cmd, connection).ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					long device_id = (((DbDataReader)(object)data).IsDBNull("device_id") ? (-1) : data.GetInt64("device_id"));
					if (device_id != -1 && rs.ContainsKey(device_id))
					{
						DeviceInfo device = rs[device_id];
						device.LastData.Id = data.GetInt64("id");
						device.TimestampUTC = (((DbDataReader)(object)data).IsDBNull("timestamp_utc") ? 0 : data.GetInt64("timestamp_utc"));
						device.UpdateTimeUTC = (((DbDataReader)(object)data).IsDBNull("updatetime_utc") ? 0 : data.GetInt64("updatetime_utc"));
						device.LastData.TimestampUpdateUTC = (((DbDataReader)(object)data).IsDBNull("timestamp_utc") ? 0 : data.GetInt64("timestamp_utc"));
						device.DateTime = data.GetDateTime("trktime");
						device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
						device.GPS.Latitude = (((DbDataReader)(object)data).IsDBNull("latitude") ? 0.0 : data.GetDouble("latitude"));
						device.GPS.Longitude = (((DbDataReader)(object)data).IsDBNull("longitude") ? 0.0 : data.GetDouble("longitude"));
						device.GPS.Altitude = ((!((DbDataReader)(object)data).IsDBNull("altitude")) ? data.GetInt32("altitude") : 0);
						device.GPS.Mileage = (((DbDataReader)(object)data).IsDBNull("mileage") ? 0.0 : data.GetDouble("mileage"));
						device.GPS.Speed = (((DbDataReader)(object)data).IsDBNull("speed") ? 0.0 : data.GetDouble("speed"));
						device.Driver.LastTimeDriving = (((DbDataReader)(object)data).IsDBNull("last_time_driving") ? 0 : data.GetInt64("last_time_driving"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["direction"].ToString()))
						{
							device.General.Direction = ((!((DbDataReader)(object)data).IsDBNull("direction")) ? data.GetInt32("direction") : 0);
							device.GPS.Heading = ((!((DbDataReader)(object)data).IsDBNull("direction")) ? data.GetInt32("direction") : 0);
						}
						device.GPS.Address = ((DbDataReader)(object)data)["address"].ToString();
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["obd_info"].ToString()))
						{
							device.Utilities.Obd = JsonConvert.DeserializeObject<OBDModel>(((DbDataReader)(object)data)["obd_info"].ToString());
						}
						device.General.Satellite = ((!((DbDataReader)(object)data).IsDBNull("satellites")) ? data.GetInt32("satellites") : 0);
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["gsm_signal"].ToString()))
						{
							device.General.GSMSignal = ((!((DbDataReader)(object)data).IsDBNull("gsm_signal")) ? data.GetInt32("gsm_signal") : 0);
						}
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["gsm_level"].ToString()))
						{
							device.General.GsmLevel = ((!((DbDataReader)(object)data).IsDBNull("gsm_level")) ? data.GetInt32("gsm_level") : 0);
						}
						device.General.PowerVol = (((DbDataReader)(object)data).IsDBNull("power_voltage") ? 0.0 : data.GetDouble("power_voltage"));
						device.General.BatteryVol = (((DbDataReader)(object)data).IsDBNull("battery_voltage") ? 0.0 : data.GetDouble("battery_voltage"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["battery_level"].ToString()))
						{
							device.General.BatteryLevel = ((!((DbDataReader)(object)data).IsDBNull("battery_level")) ? data.GetInt32("battery_level") : 0);
						}
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["battery_ischarged"].ToString()))
						{
							device.General.BatteryIsCharged = Convert.ToInt32(((DbDataReader)(object)data)["battery_ischarged"].ToString()) == 1;
						}
						device.General.BatteryPercent = (((DbDataReader)(object)data).IsDBNull("battery_percent") ? 0.0 : data.GetDouble("battery_percent"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["memory_type"].ToString()))
						{
							device.General.MemoryType = ((!((DbDataReader)(object)data).IsDBNull("memory_type")) ? data.GetInt32("memory_type") : 0);
						}
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["memory_status"].ToString()))
						{
							device.General.MemoryStatus = ((!((DbDataReader)(object)data).IsDBNull("memory_status")) ? data.GetInt32("memory_status") : 0);
						}
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["device_temperature"].ToString()))
						{
							device.General.Temperature = ((!((DbDataReader)(object)data).IsDBNull("device_temperature")) ? data.GetInt32("device_temperature") : 0);
						}
						device.General.Uptime = (((DbDataReader)(object)data).IsDBNull("device_uptime") ? 0.0 : data.GetDouble("device_uptime"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["status"].ToString()))
						{
							device.General.Status = (Constants.DevStatus)Convert.ToInt32(((DbDataReader)(object)data)["status"].ToString());
						}
						device.NoGPS = device.General.Status == Constants.DevStatus.LOST_GPS;
						device.LastData.Mileage = (((DbDataReader)(object)data).IsDBNull("mileage") ? 0.0 : data.GetDouble("mileage"));
						device.Driver.DriverLicense = (((DbDataReader)(object)data).IsDBNull("drivercode") ? string.Empty : data.GetString("drivercode"));
						device.Driver.Name = (((DbDataReader)(object)data).IsDBNull("driver_name") ? string.Empty : data.GetString("driver_name"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["driver_info"].ToString()))
						{
							string driveInfo = (((DbDataReader)(object)data).IsDBNull("driver_info") ? "{}" : data.GetString("driver_info"));
							device.Driver.DriverInfo = JsonConvert.DeserializeObject<DriverInfo>(driveInfo);
						}
						device.Driver.PreDrivercode = (((DbDataReader)(object)data).IsDBNull("pre_drivercode") ? string.Empty : data.GetString("pre_drivercode"));
						device.LastData.Geofence.Id = ((!((DbDataReader)(object)data).IsDBNull("geofence_id")) ? data.GetInt32("geofence_id") : 0);
						device.LastData.StatusDuration = (((DbDataReader)(object)data).IsDBNull("status_duration") ? 0.0 : data.GetDouble("status_duration"));
						device.LastData.TodayDistance = (((DbDataReader)(object)data).IsDBNull("today_distance") ? 0.0 : data.GetDouble("today_distance"));
						device.LastData.TodayDriving = (((DbDataReader)(object)data).IsDBNull("today_driving_total") ? 0.0 : data.GetDouble("today_driving_total"));
						device.LastData.TodayMoving = (((DbDataReader)(object)data).IsDBNull("today_move_duration") ? 0.0 : data.GetDouble("today_move_duration"));
						device.LastData.TodayEngineOn = ((!((DbDataReader)(object)data).IsDBNull("today_engine_on")) ? data.GetInt32("today_engine_on") : 0);
						device.LastData.TodayEngineOnStop = ((!((DbDataReader)(object)data).IsDBNull("today_engine_on_stop")) ? data.GetInt32("today_engine_on_stop") : 0);
						device.LastData.StartStatusTS = (((DbDataReader)(object)data).IsDBNull("start_status_ts") ? 0 : data.GetInt64("start_status_ts"));
						device.LastData.StartEngineOnStopTS = (((DbDataReader)(object)data).IsDBNull("start_engine_on_stop_ts") ? 0 : data.GetInt64("start_engine_on_stop_ts"));
						device.Driver.DrivingTime = (((DbDataReader)(object)data).IsDBNull("today_driving_current") ? 0.0 : data.GetDouble("today_driving_current"));
						string inputJs = (((DbDataReader)(object)data).IsDBNull("input_js") ? "{}" : data.GetString("input_js"));
						device.General.InputObj = JsonConvert.DeserializeObject<InputState>(inputJs);
						device.General.Input = ((!((DbDataReader)(object)data).IsDBNull("input")) ? data.GetInt32("input") : 0);
						device.Measurement.Input1 = ((!((DbDataReader)(object)data).IsDBNull("input1")) ? data.GetInt32("input1") : 0);
						device.Measurement.Input2 = ((!((DbDataReader)(object)data).IsDBNull("input2")) ? data.GetInt32("input2") : 0);
						device.Measurement.Input3 = ((!((DbDataReader)(object)data).IsDBNull("input3")) ? data.GetInt32("input3") : 0);
						device.Measurement.Input4 = ((!((DbDataReader)(object)data).IsDBNull("input4")) ? data.GetInt32("input4") : 0);
						device.Measurement.Input5 = ((!((DbDataReader)(object)data).IsDBNull("input5")) ? data.GetInt32("input5") : 0);
						device.Measurement.Input6 = ((!((DbDataReader)(object)data).IsDBNull("input6")) ? data.GetInt32("input6") : 0);
						device.Measurement.Input7 = ((!((DbDataReader)(object)data).IsDBNull("input7")) ? data.GetInt32("input7") : 0);
						device.Measurement.Input8 = ((!((DbDataReader)(object)data).IsDBNull("input8")) ? data.GetInt32("input8") : 0);
						device.Measurement.Input9 = ((!((DbDataReader)(object)data).IsDBNull("input9")) ? data.GetInt32("input9") : 0);
						device.Measurement.Input10 = ((!((DbDataReader)(object)data).IsDBNull("input10")) ? data.GetInt32("input10") : 0);
						device.Measurement.Input11 = ((!((DbDataReader)(object)data).IsDBNull("input11")) ? data.GetInt32("input11") : 0);
						device.Measurement.Input12 = ((!((DbDataReader)(object)data).IsDBNull("input12")) ? data.GetInt32("input12") : 0);
						device.Measurement.Input13 = ((!((DbDataReader)(object)data).IsDBNull("input13")) ? data.GetInt32("input13") : 0);
						device.Measurement.Input14 = ((!((DbDataReader)(object)data).IsDBNull("input14")) ? data.GetInt32("input14") : 0);
						device.Measurement.Input15 = ((!((DbDataReader)(object)data).IsDBNull("input15")) ? data.GetInt32("input15") : 0);
						device.Measurement.Odo1 = (((DbDataReader)(object)data).IsDBNull("odo1") ? 0.0 : data.GetDouble("odo1"));
						device.Measurement.Odo2 = (((DbDataReader)(object)data).IsDBNull("odo2") ? 0.0 : data.GetDouble("odo2"));
						device.Measurement.Odo3 = (((DbDataReader)(object)data).IsDBNull("odo3") ? 0.0 : data.GetDouble("odo3"));
						device.Measurement.Odo4 = (((DbDataReader)(object)data).IsDBNull("odo4") ? 0.0 : data.GetDouble("odo4"));
						device.Measurement.Odo5 = (((DbDataReader)(object)data).IsDBNull("odo5") ? 0.0 : data.GetDouble("odo5"));
					}
				}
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
		return rs.Values.ToList();
	}

	public static List<DeviceInfo> GetListDeviceByTrktime(string trktime)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<long, DeviceInfo> rs = new Dictionary<long, DeviceInfo>();
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = $"SELECT a.*, e.trktime, c.protocol as protocol_name,c.name as model_name, d.limit_speed as limit_speed,d.toll_station_type, d.qcvn_code as transport_qcvn_code,d.typenamevi,d.typenameen,b.name as business_unit,p.pro_name\r\n                    FROM tbl_devices a \r\n                    LEFT JOIN tbl_users b ON a.username = b.username \r\n                    LEFT JOIN tbl_dev_type c ON c.id = a.devtype \r\n                    LEFT JOIN tbl_car_type d ON d.id = a.cartype \r\n                    LEFT JOIN tbl_lastdata_topgps e ON e.device_id = a.id \r\n                    LEFT JOIN tbl_province p on a.pro_id_qcvn31 = p.pro_id \r\n                    WHERE e.trktime >= '{trktime}' \r\n                    ORDER BY a.sort_order DESC;";
			MySqlDataReader data = new MySqlCommand(cmd, connection).ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					DeviceInfo point = new DeviceInfo(data);
					rs[point.Id] = point;
				}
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
		return rs.Values.ToList();
	}

	public static List<DeviceInfo> GetSortedListDeviceByUsername(string username)
	{
		List<DeviceInfo> devices = GetListDeviceByUsername(username);
		return VitriotoUser.sortDeviceByUsernameDeviceSort(username, devices);
	}

	public static List<DeviceInfo> GetListDeviceByLicensePlate(string license_plate)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Expected O, but got Unknown
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<long, DeviceInfo> rs = new Dictionary<long, DeviceInfo>();
		MySqlConnection connection2 = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection2).Open();
			string cmd2 = string.Format("SELECT a.*, c.protocol as protocol_name,c.name as model_name, d.limit_speed as limit_speed, d.qcvn_code as transport_qcvn_code,d.typenamevi,d.typenameen,b.name as business_unit,p.pro_name\r\n                    FROM tbl_devices a \r\n                    LEFT JOIN tbl_users b ON a.username = b.username \r\n                    LEFT JOIN tbl_dev_type c ON c.id = a.devtype \r\n                    LEFT JOIN tbl_car_type d ON d.id = a.cartype \r\n                    LEFT JOIN tbl_province p on a.pro_id_qcvn31 = p.pro_id \r\n                    WHERE a.devname = '{0}' OR a.vehicle_plate = '{0}';", license_plate);
			MySqlDataReader data2 = new MySqlCommand(cmd2, connection2).ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data2).Read())
				{
					DeviceInfo point = new DeviceInfo(data2);
					rs[point.Id] = point;
				}
			}
			finally
			{
				((IDisposable)data2)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)connection2)?.Dispose();
		}
		if (rs.Count == 0)
		{
			return rs.Values.ToList();
		}
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = string.Format("SELECT * FROM tbl_lastdata_topgps where device_id IN ({0});", string.Join(",", rs.Keys.ToList()));
			MySqlDataReader data = new MySqlCommand(cmd, connection).ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					long device_id = (((DbDataReader)(object)data).IsDBNull("device_id") ? (-1) : data.GetInt64("device_id"));
					if (device_id != -1 && rs.ContainsKey(device_id))
					{
						DeviceInfo device = rs[device_id];
						device.LastData.Id = data.GetInt64("id");
						device.TimestampUTC = (((DbDataReader)(object)data).IsDBNull("timestamp_utc") ? 0 : data.GetInt64("timestamp_utc"));
						device.UpdateTimeUTC = (((DbDataReader)(object)data).IsDBNull("updatetime_utc") ? 0 : data.GetInt64("updatetime_utc"));
						device.LastData.TimestampUpdateUTC = (((DbDataReader)(object)data).IsDBNull("timestamp_utc") ? 0 : data.GetInt64("timestamp_utc"));
						device.DateTime = data.GetDateTime("trktime");
						device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
						device.GPS.Latitude = (((DbDataReader)(object)data).IsDBNull("latitude") ? 0.0 : data.GetDouble("latitude"));
						device.GPS.Longitude = (((DbDataReader)(object)data).IsDBNull("longitude") ? 0.0 : data.GetDouble("longitude"));
						device.GPS.Altitude = ((!((DbDataReader)(object)data).IsDBNull("altitude")) ? data.GetInt32("altitude") : 0);
						device.GPS.Mileage = (((DbDataReader)(object)data).IsDBNull("mileage") ? 0.0 : data.GetDouble("mileage"));
						device.GPS.Speed = (((DbDataReader)(object)data).IsDBNull("speed") ? 0.0 : data.GetDouble("speed"));
						device.Driver.LastTimeDriving = (((DbDataReader)(object)data).IsDBNull("last_time_driving") ? 0 : data.GetInt64("last_time_driving"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["direction"].ToString()))
						{
							device.General.Direction = ((!((DbDataReader)(object)data).IsDBNull("direction")) ? data.GetInt32("direction") : 0);
							device.GPS.Heading = ((!((DbDataReader)(object)data).IsDBNull("direction")) ? data.GetInt32("direction") : 0);
						}
						device.GPS.Address = ((DbDataReader)(object)data)["address"].ToString();
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["obd_info"].ToString()))
						{
							device.Utilities.Obd = JsonConvert.DeserializeObject<OBDModel>(((DbDataReader)(object)data)["obd_info"].ToString());
						}
						device.General.Satellite = ((!((DbDataReader)(object)data).IsDBNull("satellites")) ? data.GetInt32("satellites") : 0);
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["gsm_signal"].ToString()))
						{
							device.General.GSMSignal = ((!((DbDataReader)(object)data).IsDBNull("gsm_signal")) ? data.GetInt32("gsm_signal") : 0);
						}
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["gsm_level"].ToString()))
						{
							device.General.GsmLevel = ((!((DbDataReader)(object)data).IsDBNull("gsm_level")) ? data.GetInt32("gsm_level") : 0);
						}
						device.General.PowerVol = (((DbDataReader)(object)data).IsDBNull("power_voltage") ? 0.0 : data.GetDouble("power_voltage"));
						device.General.BatteryVol = (((DbDataReader)(object)data).IsDBNull("battery_voltage") ? 0.0 : data.GetDouble("battery_voltage"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["battery_level"].ToString()))
						{
							device.General.BatteryLevel = ((!((DbDataReader)(object)data).IsDBNull("battery_level")) ? data.GetInt32("battery_level") : 0);
						}
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["battery_ischarged"].ToString()))
						{
							device.General.BatteryIsCharged = Convert.ToInt32(((DbDataReader)(object)data)["battery_ischarged"].ToString()) == 1;
						}
						device.General.BatteryPercent = (((DbDataReader)(object)data).IsDBNull("battery_percent") ? 0.0 : data.GetDouble("battery_percent"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["memory_type"].ToString()))
						{
							device.General.MemoryType = ((!((DbDataReader)(object)data).IsDBNull("memory_type")) ? data.GetInt32("memory_type") : 0);
						}
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["memory_status"].ToString()))
						{
							device.General.MemoryStatus = ((!((DbDataReader)(object)data).IsDBNull("memory_status")) ? data.GetInt32("memory_status") : 0);
						}
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["device_temperature"].ToString()))
						{
							device.General.Temperature = ((!((DbDataReader)(object)data).IsDBNull("device_temperature")) ? data.GetInt32("device_temperature") : 0);
						}
						device.General.Uptime = (((DbDataReader)(object)data).IsDBNull("device_uptime") ? 0.0 : data.GetDouble("device_uptime"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["status"].ToString()))
						{
							device.General.Status = (Constants.DevStatus)Convert.ToInt32(((DbDataReader)(object)data)["status"].ToString());
						}
						device.NoGPS = device.General.Status == Constants.DevStatus.LOST_GPS;
						device.LastData.Mileage = (((DbDataReader)(object)data).IsDBNull("mileage") ? 0.0 : data.GetDouble("mileage"));
						device.Driver.DriverLicense = (((DbDataReader)(object)data).IsDBNull("drivercode") ? string.Empty : data.GetString("drivercode"));
						device.Driver.Name = (((DbDataReader)(object)data).IsDBNull("driver_name") ? string.Empty : data.GetString("driver_name"));
						if (!string.IsNullOrEmpty(((DbDataReader)(object)data)["driver_info"].ToString()))
						{
							string driveInfo = (((DbDataReader)(object)data).IsDBNull("driver_info") ? "{}" : data.GetString("driver_info"));
							device.Driver.DriverInfo = JsonConvert.DeserializeObject<DriverInfo>(driveInfo);
						}
						device.Driver.PreDrivercode = (((DbDataReader)(object)data).IsDBNull("pre_drivercode") ? string.Empty : data.GetString("pre_drivercode"));
						device.LastData.Geofence.Id = ((!((DbDataReader)(object)data).IsDBNull("geofence_id")) ? data.GetInt32("geofence_id") : 0);
						device.LastData.StatusDuration = (((DbDataReader)(object)data).IsDBNull("status_duration") ? 0.0 : data.GetDouble("status_duration"));
						device.LastData.TodayDistance = (((DbDataReader)(object)data).IsDBNull("today_distance") ? 0.0 : data.GetDouble("today_distance"));
						device.LastData.TodayDriving = (((DbDataReader)(object)data).IsDBNull("today_driving_total") ? 0.0 : data.GetDouble("today_driving_total"));
						device.LastData.TodayMoving = (((DbDataReader)(object)data).IsDBNull("today_move_duration") ? 0.0 : data.GetDouble("today_move_duration"));
						device.LastData.TodayEngineOn = ((!((DbDataReader)(object)data).IsDBNull("today_engine_on")) ? data.GetInt32("today_engine_on") : 0);
						device.LastData.TodayEngineOnStop = ((!((DbDataReader)(object)data).IsDBNull("today_engine_on_stop")) ? data.GetInt32("today_engine_on_stop") : 0);
						device.LastData.StartStatusTS = (((DbDataReader)(object)data).IsDBNull("start_status_ts") ? 0 : data.GetInt64("start_status_ts"));
						device.LastData.StartEngineOnStopTS = (((DbDataReader)(object)data).IsDBNull("start_engine_on_stop_ts") ? 0 : data.GetInt64("start_engine_on_stop_ts"));
						device.Driver.DrivingTime = (((DbDataReader)(object)data).IsDBNull("today_driving_current") ? 0.0 : data.GetDouble("today_driving_current"));
						string inputJs = (((DbDataReader)(object)data).IsDBNull("input_js") ? "{}" : data.GetString("input_js"));
						device.General.InputObj = JsonConvert.DeserializeObject<InputState>(inputJs);
						device.General.Input = ((!((DbDataReader)(object)data).IsDBNull("input")) ? data.GetInt32("input") : 0);
						device.Measurement.Input1 = ((!((DbDataReader)(object)data).IsDBNull("input1")) ? data.GetInt32("input1") : 0);
						device.Measurement.Input2 = ((!((DbDataReader)(object)data).IsDBNull("input2")) ? data.GetInt32("input2") : 0);
						device.Measurement.Input3 = ((!((DbDataReader)(object)data).IsDBNull("input3")) ? data.GetInt32("input3") : 0);
						device.Measurement.Input4 = ((!((DbDataReader)(object)data).IsDBNull("input4")) ? data.GetInt32("input4") : 0);
						device.Measurement.Input5 = ((!((DbDataReader)(object)data).IsDBNull("input5")) ? data.GetInt32("input5") : 0);
						device.Measurement.Input6 = ((!((DbDataReader)(object)data).IsDBNull("input6")) ? data.GetInt32("input6") : 0);
						device.Measurement.Input7 = ((!((DbDataReader)(object)data).IsDBNull("input7")) ? data.GetInt32("input7") : 0);
						device.Measurement.Input8 = ((!((DbDataReader)(object)data).IsDBNull("input8")) ? data.GetInt32("input8") : 0);
						device.Measurement.Input9 = ((!((DbDataReader)(object)data).IsDBNull("input9")) ? data.GetInt32("input9") : 0);
						device.Measurement.Input10 = ((!((DbDataReader)(object)data).IsDBNull("input10")) ? data.GetInt32("input10") : 0);
						device.Measurement.Input11 = ((!((DbDataReader)(object)data).IsDBNull("input11")) ? data.GetInt32("input11") : 0);
						device.Measurement.Input12 = ((!((DbDataReader)(object)data).IsDBNull("input12")) ? data.GetInt32("input12") : 0);
						device.Measurement.Input13 = ((!((DbDataReader)(object)data).IsDBNull("input13")) ? data.GetInt32("input13") : 0);
						device.Measurement.Input14 = ((!((DbDataReader)(object)data).IsDBNull("input14")) ? data.GetInt32("input14") : 0);
						device.Measurement.Input15 = ((!((DbDataReader)(object)data).IsDBNull("input15")) ? data.GetInt32("input15") : 0);
						device.Measurement.Odo1 = (((DbDataReader)(object)data).IsDBNull("odo1") ? 0.0 : data.GetDouble("odo1"));
						device.Measurement.Odo2 = (((DbDataReader)(object)data).IsDBNull("odo2") ? 0.0 : data.GetDouble("odo2"));
						device.Measurement.Odo3 = (((DbDataReader)(object)data).IsDBNull("odo3") ? 0.0 : data.GetDouble("odo3"));
						device.Measurement.Odo4 = (((DbDataReader)(object)data).IsDBNull("odo4") ? 0.0 : data.GetDouble("odo4"));
						device.Measurement.Odo5 = (((DbDataReader)(object)data).IsDBNull("odo5") ? 0.0 : data.GetDouble("odo5"));
					}
				}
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
		return rs.Values.ToList();
	}

	public static List<DriverLoginHistory> GetDriverLoginHistory(DateTime from, DateTime to)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected O, but got Unknown
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		List<DriverLoginHistory> rs = new List<DriverLoginHistory>();
		long work_time_start = ((DateTimeOffset)from).ToUnixTimeSeconds();
		long work_time_end = ((DateTimeOffset)to).ToUnixTimeSeconds();
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = $"SELECT id, driver_name,license_number,vehicle_plate,action_type,worktime_timestamp FROM tbl_driver_login_history dlh WHERE worktime_timestamp BETWEEN {work_time_start} AND {work_time_end};";
			MySqlDataReader data = new MySqlCommand(cmd, connection).ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					DriverLoginHistory driverLoginHistory = new DriverLoginHistory(data);
					rs.Add(driverLoginHistory);
				}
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
		rs.Sort((DriverLoginHistory a, DriverLoginHistory b) => a.WorkTime.CompareTo(b.WorkTime));
		return rs;
	}

	public static List<Sensor> GetSensorByUsername(string username, string type_sensor)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected O, but got Unknown
		List<Sensor> rs = new List<Sensor>();
		List<long> device_ids = VitriotoUser.GetDeviceIds(username);
		if (device_ids.Count == 0)
		{
			return rs;
		}
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = $"SELECT d.username,d.devname,d.imei,d.vehicle_plate,ct.typenamevi,s.*\r\n                        FROM tbl_devices d \r\n                        INNER JOIN tbl_sensors s ON d.id = s.device_id \r\n                        JOIN tbl_car_type ct on d.cartype = ct.id \r\n                        WHERE d.id IN (@device_ids)\r\n                        ORDER BY s.updated_date DESC";
			MySqlCommand command = new MySqlCommand(cmd, connection);
			command.Parameters.AddWithValue("@device_ids", (object)string.Join(",", device_ids));
			if (!string.IsNullOrEmpty(type_sensor))
			{
				cmd += $" AND type_sensor = @type_sensor;";
				command.Parameters.AddWithValue("@type_sensor", (object)type_sensor);
			}
			cmd += ";";
			MySqlDataReader data = command.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					Sensor sensor = new Sensor(data);
					rs.Add(sensor);
				}
				return rs;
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

	public static List<Sensor> GetSensorByDeviceId(long device_id, string type_sensor)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected O, but got Unknown
		List<Sensor> rs = new List<Sensor>();
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = $"SELECT d.username,d.devname,d.imei,d.vehicle_plate,s.*\r\n                            FROM tbl_devices d \r\n                            INNER JOIN tbl_sensors s ON d.id = s.device_id \r\n                            WHERE device_id = {device_id} AND type_sensor = '{type_sensor}'\r\n                            ORDER BY s.updated_date DESC;";
			MySqlCommand command = new MySqlCommand(cmd, connection);
			MySqlDataReader data = command.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					Sensor sensor = new Sensor(data);
					rs.Add(sensor);
				}
				return rs;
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

	public static HashSet<string> GetBusinessUnitByUserName(string username)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		HashSet<string> rs = new HashSet<string>();
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			List<VitriotoUser> child_users = VitriotoUser.GetChildUser(username);
			List<string> usernames = child_users.Select((VitriotoUser x) => "'" + x.username + "'").ToList();
			usernames.Add("'" + username + "'");
			return usernames.Select((string s) => s.Replace("'", "")).ToHashSet();
		}
		finally
		{
			((IDisposable)connection)?.Dispose();
		}
	}

	public static HashSet<string> GetManageDepartmentByUserName(string username)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Expected O, but got Unknown
		HashSet<string> rs = new HashSet<string>();
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			List<long> device_ids = VitriotoUser.GetDeviceIds(username);
			if (device_ids.Count == 0)
			{
				return rs;
			}
			string cmd = string.Format("SELECT p.pro_name FROM  tbl_devices d JOIN tbl_province p ON d.pro_id_qcvn31 = p.pro_id WHERE d.id IN ({0});", string.Join(",", device_ids));
			MySqlCommand command = new MySqlCommand(cmd, connection);
			MySqlDataReader data = command.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					string mgnDepartment = (((DbDataReader)(object)data).IsDBNull("pro_name") ? string.Empty : data.GetString("pro_name"));
					if (!string.IsNullOrEmpty(mgnDepartment))
					{
						rs.Add(mgnDepartment);
					}
				}
				return rs;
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

	public static List<VNET_REPORT_APIS.Models.DeviceData.TollStation> GetAllTollStation()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Expected O, but got Unknown
		List<VNET_REPORT_APIS.Models.DeviceData.TollStation> rs = new List<VNET_REPORT_APIS.Models.DeviceData.TollStation>();
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = $"SELECT tts.id,tts.name, tts.station_type,ttz.zone_type,ttz.shape_type, \r\n                            ttz.radius,ttz.name_zone,ttz.description,ttz.points\r\n                            FROM tbl_toll_station tts \r\n                            JOIN tbl_toll_zone ttz\r\n                            ON tts.id = ttz.station_id;";
			MySqlCommand command = new MySqlCommand(cmd, connection);
			MySqlDataReader data = command.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					VNET_REPORT_APIS.Models.DeviceData.TollStation tollStation = new VNET_REPORT_APIS.Models.DeviceData.TollStation(data);
					rs.Add(tollStation);
				}
				return rs;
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

	public static List<TollPrice> GetPriceOfTollStationByStationId(long station_id)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected O, but got Unknown
		List<TollPrice> rs = new List<TollPrice>();
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = $"SELECT ttp.station_id,ttp.price,ttp.toll_station_type\r\n                        FROM tbl_toll_price ttp \r\n                        JOIN tbl_toll_station_types ttst \r\n                        ON ttp.toll_station_type  = ttst.id\r\n       \r\n                        WHERE ttp.station_id  = {station_id} ;";
			MySqlCommand command = new MySqlCommand(cmd, connection);
			MySqlDataReader data = command.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)data).Read())
				{
					TollPrice tollPrice = new TollPrice(data);
					rs.Add(tollPrice);
				}
				return rs;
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

	public static List<GeoLocation> GetGeoLocations(string? ids, string? locationTypeIds)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected O, but got Unknown
		List<GeoLocation> rs = new List<GeoLocation>();
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			StringBuilder sql = new StringBuilder("SELECT * FROM tbl_locations");
			MySqlCommand command = new MySqlCommand();
			command.Connection = connection;
			if (!string.IsNullOrWhiteSpace(ids))
			{
				int result2;
				List<string> idList = (from x in ids.Split(',')
					select x.Trim() into x
					where int.TryParse(x, out result2)
					select x).ToList();
				if (idList.Any())
				{
					sql.Append(" WHERE id IN (");
					for (int j = 0; j < idList.Count; j++)
					{
						string paramName2 = $"@id{j}";
						sql.Append(paramName2);
						if (j < idList.Count - 1)
						{
							sql.Append(",");
						}
						command.Parameters.AddWithValue(paramName2, (object)idList[j]);
					}
					sql.Append(")");
				}
			}
			else if (!string.IsNullOrWhiteSpace(locationTypeIds))
			{
				int result;
				List<string> typeIdList = (from x in locationTypeIds.Split(',')
					select x.Trim() into x
					where int.TryParse(x, out result)
					select x).ToList();
				if (typeIdList.Any())
				{
					sql.Append(" WHERE location_type_id IN (");
					for (int i = 0; i < typeIdList.Count; i++)
					{
						string paramName = $"@typeId{i}";
						sql.Append(paramName);
						if (i < typeIdList.Count - 1)
						{
							sql.Append(",");
						}
						command.Parameters.AddWithValue(paramName, (object)typeIdList[i]);
					}
					sql.Append(")");
				}
			}
			((DbCommand)(object)command).CommandText = sql.ToString();
			MySqlDataReader reader = command.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)reader).Read())
				{
					rs.Add(new GeoLocation(reader));
				}
				return rs;
			}
			finally
			{
				((IDisposable)reader)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)connection)?.Dispose();
		}
	}
}
