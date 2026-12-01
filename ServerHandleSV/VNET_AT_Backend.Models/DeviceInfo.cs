using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using MySqlConnector;
using Newtonsoft.Json;
using VNET_AT_Backend.Connectors;
using VNET_AT_Backend.DAO;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models.Common;
using VNET_AT_Backend.Models.DeviceData;
using VNET_AT_Backend.Models.Others;
using VNET_AT_Backend.Processors.Aithings;
using VNET_AT_Backend.Processors.Kafka;
using VNET_AT_Backend.Ultils;
using VNET_AT_Backend.Ultils.Helpers;

namespace VNET_AT_Backend.Models;

public class DeviceInfo
{
	public static string SELECT_QUERY = $"SELECT a.*, c.name as model_name, c.protocol as protocol_name, d.typenamevi as cartype_name, d.limit_speed as limit_speed, d.qcvn_code as transport_qcvn_code, b.agent as owner_agent\r\n            FROM tbl_devices a\r\n            LEFT JOIN tbl_users b ON a.username = b.username\r\n            LEFT JOIN tbl_dev_type c ON c.id = a.devtype\r\n            LEFT JOIN tbl_car_type d ON d.id = a.cartype ";

	public long Id { get; set; }

	public string DevType { get; set; } = string.Empty;


	public string NumberPlate { get; set; } = string.Empty;


	public string NumberPlateProcessed { get; set; } = string.Empty;


	public string Name { get; set; } = string.Empty;


	public string IMEI { get; set; } = string.Empty;


	public string Protocol { get; set; } = string.Empty;


	public string Model { get; set; } = string.Empty;


	public string Simno { get; set; } = string.Empty;


	public string DeviceSimno { get; set; } = string.Empty;


	public string Date { get; set; } = string.Empty;


	public string Time { get; set; } = string.Empty;


	public long DateTimeValue { get; set; }

	public DateTime DateTime { get; set; }

	public long TimestampUTC { get; set; }

	public long UpdateTimeUTC { get; set; }

	public bool Valid { get; set; } = true;


	public bool IsInsertZdata { get; set; }

	public bool IsUpsertDriverInfo { get; set; }

	public bool NoGPS { get; set; }

	public long UserId { get; set; }

	public int AlarmType { get; set; }

	public string Address { get; set; } = string.Empty;


	public int SpeedValue { get; set; }

	public string DefaultDriverCode { get; set; } = string.Empty;


	public string DefaultDriverName { get; set; } = string.Empty;


	public int TimestampDeviceConfig { get; set; }

	public string VehicleStatus { get; set; } = string.Empty;


	public string LastPackageCode { get; set; } = string.Empty;


	public List<Constants.PackageType> PackageTypes { get; set; } = new List<Constants.PackageType>();


	public string DevTypeName { get; set; } = string.Empty;


	public string CarTypeName { get; set; } = string.Empty;


	public string IconName { get; set; } = string.Empty;


	public DateTime? ActiveDate { get; set; }

	public DateTime? ActiveExpire { get; set; }

	public DateTime? NextPayTime { get; set; }

	public int Active { get; set; }

	public int StorageId { get; set; }

	public int HistoryTransfering { get; set; }

	public int IsLog { get; set; }

	public DateTime? LastTimeViewLog { get; set; }

	public string processor_model { get; set; } = string.Empty;


	public TransportType TransportType { get; set; } = new TransportType();


	public ConfigModel Config { get; set; } = new ConfigModel();


	public List<AlertModel> Alerts { get; set; } = new List<AlertModel>();


	public AlertSummaryModel AlertSummary { get; set; } = new AlertSummaryModel();


	public UserModel User { get; set; } = new UserModel();


	public ImageModel PhotoInfo { get; set; } = new ImageModel();


	public DriverModel Driver { get; set; } = new DriverModel();


	public MeasurementModel Measurement { get; set; } = new MeasurementModel();


	public GeneralModel General { get; set; } = new GeneralModel();


	public GPSModel GPS { get; set; } = new GPSModel();


	public SpeedModel Speed { get; set; } = new SpeedModel();


	public LastDataModel LastData { get; set; } = new LastDataModel();


	public UtilitiesModel Utilities { get; set; } = new UtilitiesModel();


	public Dictionary<long, DeviceSensor> Sensors { get; set; } = new Dictionary<long, DeviceSensor>();


	public int UseLastValidSensor { get; set; }

	public MeasurementModel ValidMeasurement { get; set; } = new MeasurementModel();


	public bool need_to_update { get; set; }

	public DateTime UpdatedAt { get; set; } = DateTime.MinValue;


	public DateTime LastSaveZdataDataTime { get; set; } = DateTime.MinValue;


	public long LastTimeCalculateGPS { get; set; }

	public int need_firmware_update { get; set; }

	public int overwrite_timezone_config { get; set; }

	public int is_changed_storageid { get; set; }

	public DateTime LastKafkaPackageTime { get; set; } = DateTime.MinValue;


	public DateTime LastSmboxPackageTime { get; set; } = DateTime.MinValue;


	public DeviceInfo()
	{
	}

	public DeviceInfo(MySqlDataReader data)
	{
		User = new UserModel();
		General = new GeneralModel();
		GPS = new GPSModel();
		Driver = new DriverModel();
		Measurement = new MeasurementModel();
		ValidMeasurement = new MeasurementModel();
		Speed = new SpeedModel();
		Utilities = new UtilitiesModel();
		TransportType = new TransportType();
		LastData = new LastDataModel();
		Config = new ConfigModel();
		Alerts = new List<AlertModel>();
		PackageTypes = new List<Constants.PackageType>();
		AlertSummary = new AlertSummaryModel();
		try
		{
			Valid = true;
			Id = Convert.ToInt64(data["id"]);
			Name = (data.IsDBNull("devname") ? string.Empty : data.GetString("devname"));
			NumberPlate = (data.IsDBNull("vehicle_plate") ? string.Empty : data.GetString("vehicle_plate").Trim());
			IMEI = (data.IsDBNull("imei") ? string.Empty : data.GetString("imei"));
			DevType = (data.IsDBNull("devtype") ? "0" : data.GetString("devtype"));
			Utilities.Obd = new OBDModel();
			Utilities.Obd.VinNumber = (data.IsDBNull("vin_no") ? string.Empty : data.GetString("vin_no"));
			Simno = (data.IsDBNull("simno") ? string.Empty : data.GetString("simno"));
			TransportType.Id = ((!data.IsDBNull("cartype")) ? data.GetInt32("cartype") : 0);
			TransportType.MaxSpeed = (data.IsDBNull("limit_speed") ? 150 : ((int)data.GetDouble("limit_speed")));
			TransportType.Code = (data.IsDBNull("transport_qcvn_code") ? string.Empty : data.GetString("transport_qcvn_code"));
			UpdatedAt = (data.IsDBNull(data.GetOrdinal("updated_at")) ? DateTime.MinValue : data.GetDateTime("updated_at"));
			Model = (data.IsDBNull("model_name") ? string.Empty : data.GetString("model_name"));
			DevTypeName = (data.IsDBNull("model_name") ? string.Empty : data.GetString("model_name"));
			Protocol = (data.IsDBNull("protocol_name") ? string.Empty : data.GetString("protocol_name"));
			CarTypeName = (data.IsDBNull("cartype_name") ? string.Empty : data.GetString("cartype_name"));
			IconName = (data.IsDBNull("icon") ? string.Empty : data.GetString("icon"));
			ActiveDate = (data.IsDBNull("activedate") ? null : new DateTime?(data.GetDateTime("activedate")));
			ActiveExpire = (data.IsDBNull("active_expired") ? null : new DateTime?(data.GetDateTime("active_expired")));
			NextPayTime = (data.IsDBNull("nextpaytime") ? null : new DateTime?(data.GetDateTime("nextpaytime")));
			Active = ((!data.IsDBNull("active")) ? data.GetInt32("active") : 0);
			StorageId = ((!data.IsDBNull("storage_id")) ? data.GetInt32("storage_id") : 0);
			IsLog = ((!data.IsDBNull("is_debug")) ? data.GetInt32("is_debug") : 0);
			UseLastValidSensor = ((!data.IsDBNull("use_last_valid_sensor")) ? data.GetInt32("use_last_valid_sensor") : 0);
			DefaultDriverCode = (data.IsDBNull("driver_code") ? string.Empty : data.GetString("driver_code"));
			DefaultDriverName = (data.IsDBNull("driver") ? string.Empty : data.GetString("driver"));
			string ex2 = (data.IsDBNull("extensions") ? "{}" : data.GetString("extensions"));
			if (!string.IsNullOrEmpty(ex2))
			{
				dynamic extensions = JsonConvert.DeserializeObject<object>(ex2);
				Config.MaxSpeed = ((extensions.maxSpeed == null) ? ((object)150) : int.Parse(extensions.maxSpeed.ToString()));
				Config.MinSpeed = ((extensions.minSpeed == null) ? ((object)4) : int.Parse(extensions.minSpeed.ToString()));
				Config.RadiusStop = ((extensions.radiusStop == null) ? ((object)100) : int.Parse(extensions.radiusStop.ToString()));
				int timezoneMinute = 420;
				if (extensions.timeZone != null)
				{
					int.TryParse(extensions.timeZone.ToString(), out timezoneMinute);
				}
				Config.TimeZoneMinute = timezoneMinute;
				if (Config.TimeZoneMinute > 0.0)
				{
					Config.IsTimeZoneConfig = true;
				}
				int isThirdParty = ((extensions.isThirdParty == null) ? ((object)0) : int.Parse(extensions.isThirdParty.ToString()));
				Config.IsThirdParty = isThirdParty == 1;
				Config.TimeoutGprs = ((extensions.timeoutGprs == null) ? ((object)60) : int.Parse(extensions.timeoutGprs.ToString()));
				Config.MinStopDuration = ((extensions.minStopDuration == null) ? ((object)600) : int.Parse(extensions.minStopDuration.ToString()));
			}
			if (!data.IsDBNull("using_toll_fee") && data.GetInt32("using_toll_fee") == 1)
			{
				Config.CheckTollStation = true;
			}
			else
			{
				Config.CheckTollStation = false;
			}
			Config.ParamDistance = (data.IsDBNull("param_distance") ? 1.0 : data.GetDouble("param_distance"));
			string numberplateProcessed = "";
			if (MF.CheckNumberplate(NumberPlate, out numberplateProcessed))
			{
				Config.IsGovernment = true;
				NumberPlateProcessed = numberplateProcessed;
			}
			User.UserName = (data.IsDBNull("username") ? string.Empty : data.GetString("username"));
			User.Agent = (data.IsDBNull("owner_agent") ? string.Empty : data.GetString("owner_agent"));
			if (Global.DataFrameDevices.Keys.Contains(IMEI))
			{
				DeviceInfo deviceInfoOld = Global.DataFrameDevices[IMEI];
				AlertSummary.TimeCheckedMaxSpeed = deviceInfoOld.AlertSummary.TimeCheckedMaxSpeed;
				AlertSummary.TimeCheckStopping = deviceInfoOld.AlertSummary.TimeCheckStopping;
			}
			if (Global.DataFrameDevices.ContainsKey(IMEI))
			{
				DeviceInfo deviceOld = Global.DataFrameDevices[IMEI];
				AlertSummary = deviceOld.AlertSummary;
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("Parse DeviceInfo (" + Id + " - " + IMEI + " - " + Name + ") error with message: " + ex.Message);
			Valid = false;
		}
	}

	public void ActiveViewLog()
	{
		IsLog = 1;
		LastTimeViewLog = DateTime.UtcNow.AddHours(7.0);
	}

	public void DeactiveViewLog()
	{
		IsLog = 0;
	}

	public void ValidateDeviceStateBeforeApplyPackage(DateTime gmt7Now)
	{
		if (General.Status == Constants.DevStatus.LOST_GPRS)
		{
			IndentifyDeviceStatus();
		}
		if (DateTime.ToString("yyyy-MM-dd HH:mm:ss") == "0001-01-01 00:00:00")
		{
			DateTime = gmt7Now;
			if (IsLog == 1)
			{
				Logger.PrintError("Device `" + IMEI + "` have invalid DateTime (0001-01-01 00:00:00), reset to current " + DateTime.ToString("yyyy-MM-dd HH:mm:ss"));
			}
		}
		if (processor_model == "KAFKA")
		{
			if (!Config.IsTimeZoneConfig || (Config.IsTimeZoneConfig && Config.TimeZoneMinute != 420.0))
			{
				Config.IsTimeZoneConfig = true;
				Config.TimeZoneMinute = 420.0;
				overwrite_timezone_config = 1;
			}
			else
			{
				overwrite_timezone_config = 0;
			}
		}
	}

	public void KafkaApplyPackageDateTime(DateTime package_timestamp_gmt7)
	{
		DateTime = package_timestamp_gmt7;
		Date = DateTime.ToString("ddMMyy");
		Date = MF.FixDateMonth00Error(Date);
		Time = DateTime.ToString("HHmmss");
		DateTime timestampUTC = package_timestamp_gmt7.AddHours(-7.0);
		TimestampUTC = new DateTimeOffset(timestampUTC).ToUnixTimeSeconds();
		UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
		DateTimeValue = new DateTimeOffset(DateTime).ToUnixTimeSeconds();
	}

	/// <summary>
	/// Xác định "nguồn dữ liệu" (storage) của thiết bị theo processor vừa nhận gói.
	/// StorageId: 0 = Unbox (cổng TCP common), 27 = Box9 (Kafka), 28 = Aithings/TCP trực tiếp, 29 = Smbox.
	/// Khi đổi, set is_changed_storageid = 1 để job "database-upsert-storageid" ghi xuống tbl_devices.
	/// (Viết lại từ switch-theo-độ-dài-chuỗi do ILSpy sinh ra; logic giữ nguyên.)
	/// </summary>
	public void AlterStorageId(DateTime gmt7Now, int? storage_id = null)
	{
		switch (processor_model)
		{
		case "KAFKA":
			if (storage_id.HasValue && StorageId != storage_id.Value)
			{
				StorageId = storage_id.Value;
				is_changed_storageid = 1;
			}
			else if (StorageId == 29 && (gmt7Now - LastSmboxPackageTime).TotalMinutes > 15.0)
			{
				// Đang ở Smbox nhưng >15 phút không có gói Smbox -> chuyển về Box9 (Kafka)
				StorageId = 27;
				is_changed_storageid = 1;
			}
			break;
		case "SMBOX":
		case "AITHINGS":
			if (storage_id.HasValue && StorageId != storage_id.Value)
			{
				StorageId = storage_id.Value;
				is_changed_storageid = 1;
			}
			else if (StorageId != 29)
			{
				StorageId = 29;
				is_changed_storageid = 1;
			}
			break;
		case "EV04":
		case "EV04_TCP":
		case "TG102_TCP":
			SetStorageIdIfChanged(28);
			break;
		case "EV04_TCP_COMMON":
		case "TG102_TCP_COMMON":
			SetStorageIdIfChanged(0);
			break;
		}
	}

	private void SetStorageIdIfChanged(int targetStorageId)
	{
		if (StorageId != targetStorageId)
		{
			StorageId = targetStorageId;
			is_changed_storageid = 1;
		}
	}

	public bool IsSourceWinning(string processorModel)
	{
		if (processorModel == "SMBOX")
		{
			return StorageId == 29;
		}
		if (processorModel == "KAFKA")
		{
			return StorageId != 29;
		}
		return true;
	}

	public void IndentifyDeviceStatus()
	{
		if (GPS.Latitude == 0.0 || GPS.Longitude == 0.0 || NoGPS)
		{
			General.Status = Constants.DevStatus.LOST_GPS;
		}
		else if (GPS.Speed > 0.0)
		{
			General.Status = Constants.DevStatus.RUNNING;
		}
		else
		{
			General.Status = Constants.DevStatus.STOPPED;
		}
	}

	public void ApplyTCPAlertPackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		AlarmType = 5;
		string dataCode = strHex.Substring(24, 4);
		string value = strHex.Substring(28, 4);
		Constants.EventType eventType = Constants.EventType.none;
		switch (dataCode)
		{
		case "0100":
			if (value == "0300")
			{
				eventType = Constants.EventType.external_power_cut;
			}
			if (value == "0400")
			{
				eventType = Constants.EventType.external_power_connected;
			}
			break;
		case "0200":
			if (value == "0000")
			{
				eventType = Constants.EventType.battery_low;
			}
			break;
		case "0300":
			if (value == "0100")
			{
				eventType = Constants.EventType.shock;
			}
			break;
		}
		if (eventType != 0)
		{
			AlertModel alert = new AlertModel();
			alert.Type = "Device";
			alert.Message = eventType.ToString();
			alert.TypeOfEvent = eventType;
			alert.GeofenceId = LastData.Geofence.Id;
			alert.GeofenceName = LastData.Geofence.Name;
			alert.UserId = User.Id;
			alert.DeviceId = Id;
			alert.DeviceName = Name;
			alert.Latitude = GPS.Latitude;
			alert.Longitude = GPS.Longitude;
			alert.Address = GPS.Address;
			alert.SerialNumber = IMEI;
			Alerts.Add(alert);
		}
		need_to_update = true;
	}

	public void ApplyTCPConfigPackage(byte[] data)
	{
		need_to_update = true;
	}

	public void ApplyTCPDriverPackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		if (!PackageTypes.Contains(Constants.PackageType.Driver))
		{
			PackageTypes.Add(Constants.PackageType.Driver);
		}
		Convert.ToInt32(strHex.Substring(24, 2), 16);
		string drivingOver4hNo = strHex.Substring(42, 2);
		string drivingOver4hTime = MF.ReverseByte(strHex.Substring(44, 4));
		int drivingTime = Convert.ToInt32(MF.ReverseByte(strHex.Substring(48, 4)), 16);
		Convert.ToInt32(MF.ReverseByte(strHex.Substring(52, 4)), 16).ToString();
		int order_of_driver = Convert.ToInt32(strHex.Substring(24, 2), 16);
		string driver_license = "";
		string driver_name = "";
		string rfid = "";
		if (strHex.Length > 64)
		{
			if (order_of_driver != 0)
			{
				rfid = MF.RemoveSpecialChar(strHex.Substring(26, 16).Trim());
				driver_license = MF.RemoveSpecialChar(MF.HexToString(strHex.Substring(52, 32))).Trim();
				driver_name = MF.HexToString(strHex.Substring(84, 48));
				driver_name = MF.RemoveUnicode(driver_name);
				driver_name = MF.RemoveSpecialChar(driver_name).Trim();
			}
			else
			{
				driver_license = DefaultDriverCode;
				driver_name = DefaultDriverName;
			}
			UpdateDriver(driver_license, driver_name, rfid);
		}
		need_to_update = true;
	}

	public void ApplyTCPGeneralPackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		General.BatteryVol = Convert.ToInt32(strHex.Substring(24, 2), 16);
		if (General.BatteryVol > 50.0)
		{
			General.BatteryVol *= 0.037;
		}
		else
		{
			General.BatteryVol /= 10.0;
		}
		General.PowerVol = Convert.ToInt32(strHex.Substring(26, 2), 16);
		if (General.PowerVol > 50.0)
		{
			General.PowerVol *= 0.12;
		}
		General.NumOverSpeed = BitConverter.ToInt16(data, 16);
		string statusBytes = strHex.Substring(36, 12);
		int firstByte = Convert.ToInt32(statusBytes.Substring(0, 2), 16);
		int acc = ((MF.CheckInput(firstByte, 0) == 1) ? 1 : 0);
		General.Input = acc;
		General.InputObj.ACC = acc;
		General.InputObj.Door = ((MF.CheckInput(firstByte, 1) == 1) ? 1 : 0);
		General.InputObj.Ben = ((MF.CheckInput(firstByte, 2) == 1) ? 1 : 0);
		General.InputObj.Air = ((MF.CheckInput(firstByte, 3) == 1) ? 1 : 0);
		General.InputObj.Engine = ((MF.CheckInput(firstByte, 4) == 1) ? 1 : 0);
		General.InputObj.Power = ((MF.CheckInput(firstByte, 5) == 1) ? 1 : 0);
		General.InputObj.Buzzer = ((MF.CheckInput(firstByte, 6) == 1) ? 1 : 0);
		General.InputObj.SOS = ((MF.CheckInput(firstByte, 7) == 1) ? 1 : 0);
		Measurement.Input10 = General.InputObj.Engine;
		Measurement.Input11 = General.InputObj.Air;
		Measurement.Input12 = General.InputObj.Ben;
		Measurement.Input13 = General.InputObj.Door;
		int powerStatus = MF.CheckInput(firstByte, 5);
		General.BatteryIsCharged = powerStatus != 1;
		int secondByte = Convert.ToInt32(statusBytes.Substring(2, 2), 16);
		if (MF.CheckInput(secondByte, 2) == 1)
		{
			General.OverSpeed = 1;
		}
		else
		{
			General.OverSpeed = 0;
		}
		MF.CheckInput(secondByte, 4);
		int fourthByte = Convert.ToInt32(statusBytes.Substring(6, 2), 16);
		string memoryStatus = ((MF.CheckInput(fourthByte, 0) == 1) ? "1" : "0");
		memoryStatus = ((MF.CheckInput(fourthByte, 1) == 1) ? ("1" + memoryStatus) : ("0" + memoryStatus));
		General.MemoryStatus = Convert.ToInt32(memoryStatus, 2);
		switch (MF.CheckInput(fourthByte, 2).ToString() + MF.CheckInput(fourthByte, 3))
		{
		case "00":
			NoGPS = true;
			break;
		case "10":
			GPS.Speed = 0.0;
			break;
		case "01":
			GPS.Speed = 0.0;
			break;
		case "11":
			General.Satellite = 4;
			NoGPS = false;
			break;
		default:
			NoGPS = false;
			break;
		}
		string batteryStatus = ((MF.CheckInput(fourthByte, 6) == 1) ? "1" : "0");
		batteryStatus = ((MF.CheckInput(fourthByte, 7) == 1) ? ("1" + batteryStatus) : ("0" + batteryStatus));
		General.BatteryLevel = Convert.ToInt32(batteryStatus, 2);
		General.BatteryPercent = MF.ParseBatteryPercentFromVoltage(General.BatteryVol);
		int num12 = Convert.ToInt32(statusBytes.Substring(8, 2), 16);
		if (MF.CheckInput(num12, 6) == 1)
		{
			string str8 = MF.IntToBin(num12).PadLeft(8, '0');
			General.GSMSignal = Convert.ToInt32(str8.Substring(2), 2);
		}
		else
		{
			General.GSMSignal = 0;
		}
		General.GsmLevel = MF.ParseGsmPercent(General.GSMSignal);
		Convert.ToInt32(strHex.Substring(48, 4), 16).ToString();
		if (!PackageTypes.Contains(Constants.PackageType.General))
		{
			PackageTypes.Add(Constants.PackageType.General);
		}
		need_to_update = true;
	}

	public void ApplyTCPGPSGeneralPackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		Date = strHex.Substring(12, 6);
		Date = MF.FixDateMonth00Error(Date);
		Time = strHex.Substring(18, 6);
		string slat = strHex.Substring(24, 8);
		string lon = strHex.Substring(32, 9);
		int iInput = Convert.ToInt32(strHex.Substring(42, 2), 16);
		int numCheckNoGPS = MF.CheckInput(iInput, 0);
		NoGPS = numCheckNoGPS == 0;
		if (MF.CheckInput(iInput, 1) == 0)
		{
			slat = "-" + slat;
		}
		if (MF.CheckInput(iInput, 2) == 0)
		{
			lon = "-" + lon;
		}
		double latitude = MF.LatToWPT(slat);
		double longitude = MF.LongToWPT(lon);
		if (latitude != 0.0 && longitude != 0.0)
		{
			GPS.Latitude = latitude;
			GPS.Longitude = longitude;
		}
		General.Satellite = Convert.ToInt32(strHex.Substring(44, 2), 16);
		GPS.Velocity = Convert.ToInt32(strHex.Substring(46, 2), 16);
		GPS.Speed = Convert.ToInt32(strHex.Substring(46, 2), 16);
		GPS.Distance = BitConverter.ToInt32(data, 24);
		GPS.Mileage = GPS.Distance / 1000.0;
		GPS.Heading = Convert.ToInt32(strHex.Substring(56, 2), 16) * 2;
		if (latitude == 0.0 || longitude == 0.0 || General.Satellite == 0)
		{
			NoGPS = true;
		}
		else
		{
			NoGPS = false;
		}
		int length = strHex.Length;
		if (length >= 96)
		{
			General.BatteryVol = Convert.ToInt32(strHex.Substring(60, 2), 16);
			if (General.BatteryVol > 50.0)
			{
				General.BatteryVol *= 0.037;
			}
			else
			{
				General.BatteryVol /= 10.0;
			}
			General.PowerVol = Convert.ToInt32(strHex.Substring(62, 2), 16);
			if (General.PowerVol > 50.0)
			{
				General.PowerVol *= 0.12;
			}
			General.NumOverSpeed = BitConverter.ToInt16(data, 34);
			string text = strHex.Substring(72, 12);
			int firstByte = Convert.ToInt32(text.Substring(0, 2), 16);
			int acc = ((MF.CheckInput(firstByte, 0) == 1) ? 1 : 0);
			General.Input = acc;
			General.InputObj.ACC = acc;
			General.InputObj.Door = ((MF.CheckInput(firstByte, 1) == 1) ? 1 : 0);
			General.InputObj.Ben = ((MF.CheckInput(firstByte, 2) == 1) ? 1 : 0);
			General.InputObj.Air = ((MF.CheckInput(firstByte, 3) == 1) ? 1 : 0);
			General.InputObj.Engine = ((MF.CheckInput(firstByte, 4) == 1) ? 1 : 0);
			Measurement.Input10 = General.InputObj.Engine;
			Measurement.Input11 = General.InputObj.Air;
			Measurement.Input12 = General.InputObj.Ben;
			Measurement.Input13 = General.InputObj.Door;
			int powerStatus = MF.CheckInput(firstByte, 5);
			General.BatteryIsCharged = powerStatus != 1;
			int iInput2 = Convert.ToInt32(text.Substring(2, 2), 16);
			if (MF.CheckInput(iInput2, 2) == 1)
			{
				General.OverSpeed = 1;
			}
			else
			{
				General.OverSpeed = 0;
			}
			MF.CheckInput(iInput2, 4);
			int fourthByte = Convert.ToInt32(text.Substring(6, 2), 16);
			string memoryStatus = ((MF.CheckInput(fourthByte, 0) == 1) ? "1" : "0");
			memoryStatus = ((MF.CheckInput(fourthByte, 1) == 1) ? ("1" + memoryStatus) : ("0" + memoryStatus));
			General.MemoryStatus = Convert.ToInt32(memoryStatus, 2);
			_ = MF.CheckInput(fourthByte, 2).ToString() + MF.CheckInput(fourthByte, 3);
			string batteryStatus = ((MF.CheckInput(fourthByte, 6) == 1) ? "1" : "0");
			batteryStatus = ((MF.CheckInput(fourthByte, 7) == 1) ? ("1" + batteryStatus) : ("0" + batteryStatus));
			General.BatteryLevel = Convert.ToInt32(batteryStatus, 2);
			General.BatteryPercent = MF.ParseBatteryPercentFromVoltage(General.BatteryVol);
			int num12 = Convert.ToInt32(text.Substring(8, 2), 16);
			if (MF.CheckInput(num12, 6) == 1)
			{
				string str8 = MF.IntToBin(num12).PadLeft(8, '0');
				General.GSMSignal = Convert.ToInt32(str8.Substring(2), 2);
			}
			else
			{
				General.GSMSignal = 0;
			}
			General.GsmLevel = MF.ParseGsmPercent(General.GSMSignal);
		}
		if (length >= 112)
		{
			Measurement.Input1 = BitConverter.ToInt16(data, 42);
			Measurement.Input1 = ((Measurement.Input1 != 65535) ? Measurement.Input1 : 0);
			Measurement.Input2 = BitConverter.ToInt16(data, 44);
			Measurement.Input2 = ((Measurement.Input2 != 65535) ? Measurement.Input2 : 0);
			Measurement.Input3 = BitConverter.ToInt16(data, 46);
			Measurement.Input3 = ((Measurement.Input3 != 65535) ? Measurement.Input3 : 0);
			Measurement.Input4 = BitConverter.ToInt16(data, 48);
			Measurement.Input4 = ((Measurement.Input4 != 65535) ? Measurement.Input4 : 0);
			Measurement.Input6 = 0;
			Measurement.Input7 = 0;
		}
		if (NoGPS)
		{
			General.Status = Constants.DevStatus.LOST_GPS;
		}
		else if (GPS.Speed > 0.0)
		{
			General.Status = Constants.DevStatus.RUNNING;
		}
		else
		{
			General.Status = Constants.DevStatus.STOPPED;
		}
		if (!PackageTypes.Contains(Constants.PackageType.GPS))
		{
			PackageTypes.Add(Constants.PackageType.GPS);
		}
		if (!PackageTypes.Contains(Constants.PackageType.General))
		{
			PackageTypes.Add(Constants.PackageType.General);
		}
		need_to_update = true;
	}

	public void ApplyTCPGPSPackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		Date = strHex.Substring(12, 6);
		Date = MF.FixDateMonth00Error(Date);
		Time = strHex.Substring(18, 6);
		string slat = strHex.Substring(24, 8);
		string lon = strHex.Substring(32, 9);
		int iInput = Convert.ToInt32(strHex.Substring(42, 2), 16);
		int numCheckNoGPS = MF.CheckInput(iInput, 0);
		NoGPS = numCheckNoGPS == 0;
		if (MF.CheckInput(iInput, 1) == 0)
		{
			slat = "-" + slat;
		}
		if (MF.CheckInput(iInput, 2) == 0)
		{
			lon = "-" + lon;
		}
		double latitude = MF.LatToWPT(slat);
		double longitude = MF.LongToWPT(lon);
		if (latitude != 0.0 && longitude != 0.0)
		{
			GPS.Latitude = latitude;
			GPS.Longitude = longitude;
		}
		General.Satellite = Convert.ToInt32(strHex.Substring(44, 2), 16);
		GPS.Velocity = Convert.ToInt32(strHex.Substring(46, 2), 16);
		GPS.Speed = Convert.ToInt32(strHex.Substring(46, 2), 16);
		GPS.Distance = BitConverter.ToInt32(data, 24);
		GPS.Mileage = GPS.Distance / 1000.0;
		int heading = Convert.ToInt32(strHex.Substring(56, 2), 16) * 2;
		if (heading <= 360)
		{
			GPS.Heading = heading;
		}
		if (latitude == 0.0 || longitude == 0.0 || General.Satellite == 0)
		{
			NoGPS = true;
		}
		else
		{
			NoGPS = false;
		}
		if (NoGPS)
		{
			General.Status = Constants.DevStatus.LOST_GPS;
		}
		else if (GPS.Speed > 0.0)
		{
			General.Status = Constants.DevStatus.RUNNING;
		}
		else
		{
			General.Status = Constants.DevStatus.STOPPED;
		}
		if (!PackageTypes.Contains(Constants.PackageType.GPS))
		{
			PackageTypes.Add(Constants.PackageType.GPS);
		}
		need_to_update = true;
	}

	public void ApplyTCPImagePackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		AlarmType = 5;
		PhotoInfo = new ImageModel();
		PhotoInfo.CameraID = Convert.ToInt32(strHex.Substring(24, 2), 16);
		PhotoInfo.PhotoID = strHex.Substring(24, 2);
		string str15 = strHex.Substring(26, 2);
		int num14 = BitConverter.ToInt16(data, 14);
		int num15 = BitConverter.ToInt32(data, 16);
		PhotoInfo.ImgBuffer = strHex.Substring(40, 2048);
		PhotoInfo.PhotoBytes = num15;
		PhotoInfo.FrameNumber = num14;
		PhotoInfo.FrameSize = num15;
		PhotoInfo.FileFolder = IMEI;
		PhotoInfo.FileName = IMEI + "_" + PhotoInfo.PhotoID + ".jpg";
		PhotoInfo.FramePos = Convert.ToInt32(str15, 16);
		if (PhotoInfo.FramePos == 1)
		{
			AlarmType = 4;
		}
		if (!PackageTypes.Contains(Constants.PackageType.PhotoInfo))
		{
			PackageTypes.Add(Constants.PackageType.PhotoInfo);
		}
		need_to_update = true;
	}

	public void ApplyTCPLbsPackage(byte[] data)
	{
		LBS package = new LBS();
		package.net_mcc = BitConverter.ToInt16(data, 12);
		package.net_lac = BitConverter.ToInt16(data, 14);
		package.net_cellid = BitConverter.ToInt16(data, 16);
		package.net_mnc = data[18];
		package.reserved = data[19];
		GPS.Lbs = package;
		if (!PackageTypes.Contains(Constants.PackageType.GPS))
		{
			PackageTypes.Add(Constants.PackageType.GPS);
		}
		need_to_update = true;
	}

	public void ApplyTCPMeasurePackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		if (!PackageTypes.Contains(Constants.PackageType.Measurement))
		{
			PackageTypes.Add(Constants.PackageType.Measurement);
		}
		Measurement.Input1 = BitConverter.ToUInt16(data, 12);
		Measurement.Input1 = ((Measurement.Input1 != 65535) ? Measurement.Input1 : 0);
		Measurement.Input2 = BitConverter.ToUInt16(data, 14);
		Measurement.Input2 = ((Measurement.Input2 != 65535) ? Measurement.Input2 : 0);
		Measurement.Input3 = BitConverter.ToUInt16(data, 16);
		Measurement.Input3 = ((Measurement.Input3 != 65535) ? Measurement.Input3 : 0);
		Measurement.Input4 = BitConverter.ToUInt16(data, 18);
		Measurement.Input4 = ((Measurement.Input4 != 65535) ? Measurement.Input4 : 0);
		Measurement.Input5 = BitConverter.ToUInt16(data, 36);
		Measurement.Input5 = ((Measurement.Input5 != 65535) ? Measurement.Input5 : 0);
		Measurement.Input6 = BitConverter.ToUInt16(data, 38);
		Measurement.Input6 = ((Measurement.Input6 != 65535) ? Measurement.Input6 : 0);
		Measurement.Input7 = BitConverter.ToUInt16(data, 40);
		Measurement.Input7 = ((Measurement.Input7 != 65535) ? Measurement.Input7 : 0);
		need_to_update = true;
	}

	public void ApplyTCPSpeedPackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		GPS.Heading = data[12] * 2;
		Speed.Velocity = (int)data[13];
		List<int> historical_speed = new List<int>(new int[30]);
		for (int i = 0; i < 30; i++)
		{
			historical_speed[i] = data[14 + i];
		}
		Speed.HistorySpeed = string.Join(",", historical_speed);
		if (!PackageTypes.Contains(Constants.PackageType.Speed))
		{
			PackageTypes.Add(Constants.PackageType.Speed);
		}
		need_to_update = true;
	}

	public void ApplyTCPUserPackage(byte[] data)
	{
		string strHex = Convert.ToHexString(data);
		string dataCode = strHex.Substring(24, 4);
		if (!PackageTypes.Contains(Constants.PackageType.User))
		{
			PackageTypes.Add(Constants.PackageType.User);
		}
		Utilities.U_ID = dataCode;
		int dataLength = 0;
		switch (dataCode)
		{
		case "0800":
		{
			if (!PackageTypes.Contains(Constants.PackageType.SIM))
			{
				PackageTypes.Add(Constants.PackageType.SIM);
			}
			dataLength = strHex.Length - 40;
			string simStatus = MF.HexToStr(strHex.Substring(28, dataLength));
			Utilities.SimStatus.SimStatus = simStatus;
			if (simStatus.StartsWith("SMS"))
			{
				Utilities.SimStatus.SimStatusType = Constants.SimStatusType.Normal;
				Utilities.SimStatus.Content = MF.FindContent(simStatus, "(?<=SMS:.*\\,)(.*)");
				Utilities.SimStatus.Sender = MF.FindContent(simStatus, "(?<=SMS:)(.*?)(?=,)");
			}
			else
			{
				Utilities.SimStatus.SimStatusType = Constants.SimStatusType.GPRS;
				Utilities.SimStatus.Content = MF.FindContent(simStatus, "(?<=GPRS:.*)(.*)");
				Utilities.SimStatus.Sender = "GPRS";
			}
			break;
		}
		case "0700":
		{
			if (!PackageTypes.Contains(Constants.PackageType.SIM))
			{
				PackageTypes.Add(Constants.PackageType.SIM);
			}
			dataLength = strHex.Length - 40;
			string simStatusCUSD = MF.HexToStr(strHex.Substring(28, dataLength));
			Utilities.SimStatus.SimStatus = simStatusCUSD;
			Utilities.SimStatus.SimStatusType = Constants.SimStatusType.CUSD;
			Utilities.SimStatus.Content = simStatusCUSD;
			Utilities.SimStatus.Sender = "CUSD";
			break;
		}
		case "F000":
		{
			dataLength = strHex.Length - 40;
			string obdInfo = strHex.Substring(28, dataLength);
			if (obdInfo.Length >= 42)
			{
				if (!PackageTypes.Contains(Constants.PackageType.OBD))
				{
					PackageTypes.Add(Constants.PackageType.OBD);
				}
				Utilities.Obd.VinNumber = MF.HexToStr(obdInfo.Substring(8, 34));
			}
			break;
		}
		case "0F00":
		{
			dataLength = strHex.Length - 40;
			string driveInfo = MF.HexToStr(strHex.Substring(28, dataLength));
			string[] arrDriverInfo = driveInfo.Split(',');
			if (arrDriverInfo.Length > 1)
			{
				string license = arrDriverInfo[^1].Replace("\0", "");
				string driveName = driveInfo.Replace("," + license, "").Replace("\0", "");
				driveName = MF.RemoveUnicode(driveName);
				UpdateDriver(license, driveName, string.Empty);
			}
			break;
		}
		case "0B00":
		{
			string iccid = MF.HexToStr(strHex.Substring(28, 40));
			if (!PackageTypes.Contains(Constants.PackageType.OBD))
			{
				PackageTypes.Add(Constants.PackageType.OBD);
			}
			Utilities.Obd.VinNumber = iccid;
			break;
		}
		case "0C00":
		{
			string sim_number = MF.HexToString(strHex.Substring(28, 32));
			if (!PackageTypes.Contains(Constants.PackageType.SimNumber))
			{
				PackageTypes.Add(Constants.PackageType.SimNumber);
			}
			DeviceSimno = sim_number;
			break;
		}
		}
		need_to_update = true;
	}

	public void ApplyKafkaGPSPackage(KafkaGPSPackage package, DeviceInfo old, bool applyPosition = true)
	{
		try
		{
			Net_GPSEx gpsEx = package.OriginalData?.GpsEx;
			if (gpsEx == null || gpsEx.VehicleInfo == null || gpsEx.GPSAdvanced == null || gpsEx.SpeedInfo == null)
			{
				return;
			}
			IMEI = package.deviceno;
			NetGpsExSpeedsInfo speedInfo = package.OriginalData?.GpsEx?.SpeedInfo;
			if (applyPosition)
			{
				if (package.lat != 0.0 && package.lng != 0.0)
				{
					GPS.Latitude = package.lat;
					GPS.Longitude = package.lng;
					NoGPS = false;
				}
				else
				{
					NoGPS = true;
				}
				GPS.Altitude = package.altitude;
				GPS.Speed = package.speed;
				GPS.Address = package.address;
				double new_mileage = ((gpsEx != null) ? ((double)gpsEx.VehicleInfo.mileage / 100.0) : 0.0);
				if (new_mileage == 0.0)
				{
					new_mileage = ((double?)package.OriginalData?.mileage / 100.0).GetValueOrDefault();
				}
				if (DateTime > old.DateTime && new_mileage == 0.0 && new_mileage < GPS.Mileage)
				{
					new_mileage = GPS.Mileage;
				}
				GPS.Mileage = new_mileage;
				Speed.Velocity = package.speed;
				byte[] historySpeed = ((speedInfo != null && speedInfo.historySpeed != null) ? speedInfo.historySpeed.Take(speedInfo.historySpeedNum).ToArray() : Array.Empty<byte>());
				Speed.HistorySpeed = string.Join(",", historySpeed);
				GPS.Heading = package.direction;
			}
			General.Satellite = (package.OriginalData?.GpsEx?.GPSAdvanced?.planetNum).GetValueOrDefault();
			General.GSMSignal = (package.OriginalData.signalStrength - -128) * 100 / 255;
			General.GsmLevel = General.GSMSignal;
			ThirdPartyIOState ioState = new ThirdPartyIOState(speedInfo?.ioState ?? 0);
			InputState inputObj = General.InputObj;
			AddInfoModel originalData = package.OriginalData;
			inputObj.ACC = ((originalData != null && (originalData.GpsEx?.VehicleInfo?.accState).GetValueOrDefault()) ? 1 : 0);
			General.InputObj.Door = ioState.getDoor();
			General.InputObj.Ben = ioState.getBen();
			switch ((package.OriginalData?.GpsEx?.SensorInfo != null) ? package.OriginalData.GpsEx.SensorInfo.reserverd2 : 0)
			{
			case 0:
				General.InputObj.Air = ioState.getAir();
				General.InputObj.Engine = ioState.getEngine();
				break;
			case 1:
				General.InputObj.Air = 1;
				General.InputObj.Engine = 0;
				break;
			case 2:
				General.InputObj.Air = 0;
				General.InputObj.Engine = 1;
				break;
			case 3:
				General.InputObj.Air = 1;
				General.InputObj.Engine = 1;
				break;
			}
			GeneralModel general = General;
			AddInfoModel originalData2 = package.OriginalData;
			general.Input = ((originalData2 != null && (originalData2.GpsEx?.VehicleInfo?.accState).GetValueOrDefault()) ? 1 : 0);
			if (package.OriginalData?.GpsEx != null)
			{
				if (package.OriginalData.GpsEx.SensorInfo != null)
				{
					SensorInfo s = package.OriginalData.GpsEx.SensorInfo;
					Measurement.Input1 = ((s.Sensor1 != Constants.ERROR_VALUE) ? s.Sensor1 : 0);
					Measurement.Input2 = ((s.Sensor2 != Constants.ERROR_VALUE) ? s.Sensor2 : 0);
					Measurement.Input3 = ((s.Sensor3 != Constants.ERROR_VALUE) ? s.Sensor3 : 0);
					Measurement.Input4 = ((s.Sensor4 != Constants.ERROR_VALUE) ? s.Sensor4 : 0);
					Measurement.Input5 = ((s.Sensor5 != Constants.ERROR_VALUE) ? s.Sensor5 : 0);
					Measurement.Input6 = ((s.Sensor6 != Constants.ERROR_VALUE) ? s.Sensor6 : 0);
					Measurement.Input7 = ((s.Sensor7 != Constants.ERROR_VALUE) ? s.Sensor7 : 0);
					Measurement.Input8 = ((s.Sensor8 != Constants.ERROR_VALUE) ? s.Sensor8 : 0);
					Measurement.Input9 = s.reserverd2;
				}
				Measurement.Input10 = General.InputObj.Engine;
				Measurement.Input11 = General.InputObj.Air;
				Measurement.Input12 = General.InputObj.Ben;
				Measurement.Input13 = General.InputObj.Door;
				if (Measurement.Input1 == 0)
				{
					Measurement.Input1 = old.Measurement.Input1;
				}
				if (Measurement.Input2 == 0)
				{
					Measurement.Input2 = old.Measurement.Input2;
				}
				if (Measurement.Input3 == 0)
				{
					Measurement.Input3 = old.Measurement.Input3;
				}
				if (Measurement.Input4 == 0)
				{
					Measurement.Input4 = old.Measurement.Input4;
				}
				if (Measurement.Input5 == 0)
				{
					Measurement.Input5 = old.Measurement.Input5;
				}
				if (Measurement.Input6 == 0)
				{
					Measurement.Input6 = old.Measurement.Input6;
				}
				if (Measurement.Input7 == 0)
				{
					Measurement.Input7 = old.Measurement.Input7;
				}
				if (Measurement.Input8 == 0)
				{
					Measurement.Input8 = old.Measurement.Input8;
				}
			}
			Measurement.Input14 = 0;
			Measurement.Input15 = 0;
			SensorInfoNoHub sensorInfoNoHub = package.OriginalData?.GpsEx?.SensorInfoNoHub;
			if (sensorInfoNoHub?.Prefix != null && Constants.SENSOR_NO_HUB_PREFIX == MF.ConvertBase64ByteToString(sensorInfoNoHub.Prefix))
			{
				if (sensorInfoNoHub.Sensor9 != null)
				{
					int sensor11 = MF.ConvertBase64ByteToInt(sensorInfoNoHub.Sensor9);
					Measurement.Input14 = sensor11;
				}
				if (sensorInfoNoHub.Sensor10 != null)
				{
					int sensor10 = MF.ConvertBase64ByteToInt(sensorInfoNoHub.Sensor10);
					Measurement.Input15 = sensor10;
				}
			}
			if (Measurement.Odo1 > GPS.Mileage && GPS.Mileage > 0.0)
			{
				Measurement.Odo1 = GPS.Mileage;
			}
			Measurement.Odo2 = 0.0;
			Measurement.Odo3 = 0.0;
			Measurement.Odo4 = 0.0;
			Measurement.Odo5 = 0.0;
			General.PowerOutStatus = 0;
			General.PowerVol = 12.0;
			General.BatteryVol = 12.0;
			General.BatteryPercent = 100.0;
			General.BatteryLevel = 100;
			General.BatteryIsCharged = false;
			General.MemoryType = 0;
			General.MemoryStatus = 0;
			General.Temperature = 30;
			General.Uptime = 0.0;
			if (applyPosition)
			{
				if (NoGPS)
				{
					General.Status = Constants.DevStatus.LOST_GPS;
				}
				else
				{
					General.Status = ((package.speed == 0.0) ? Constants.DevStatus.STOPPED : Constants.DevStatus.RUNNING);
				}
				LastData.Mileage = ((package.OriginalData.GpsEx != null) ? ((double)package.OriginalData.GpsEx.VehicleInfo.mileage / 100.0) : 0.0);
			}
			if (!PackageTypes.Contains(Constants.PackageType.GPS))
			{
				PackageTypes.Add(Constants.PackageType.GPS);
			}
			if (!PackageTypes.Contains(Constants.PackageType.Speed))
			{
				PackageTypes.Add(Constants.PackageType.Speed);
			}
			need_to_update = true;
			if (IsLog == 1)
			{
				Logger.PrintLog("ApplyKafkaGPSPackage IMEI `" + IMEI + "` success: " + package.dateTime.ToString("yyyy-MM-dd HH:mm:ss") + " - " + GPS.Latitude + "," + GPS.Longitude + " - Speed: " + GPS.Speed);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("ApplyKafkaGPSPackage IMEI `" + IMEI + "` error: " + ex.Message);
		}
	}

	public void ApplyKafkaSleepPackage(KafkaGPSPackage package, MeasurementModel old)
	{
		try
		{
			IMEI = package.deviceno;
			if (package.lat != 0.0 && package.lng != 0.0)
			{
				GPS.Latitude = package.lat;
				GPS.Longitude = package.lng;
				NoGPS = false;
			}
			else
			{
				NoGPS = true;
			}
			GPS.Altitude = package.altitude;
			GPS.Speed = package.speed;
			GPS.Address = package.address;
			Speed.Velocity = package.speed;
			NetGpsExSpeedsInfo speedInfo = package.OriginalData?.GpsEx?.SpeedInfo;
			byte[] historySpeed = ((speedInfo != null && speedInfo.historySpeed != null) ? speedInfo.historySpeed.Take(speedInfo.historySpeedNum).ToArray() : Array.Empty<byte>());
			GPS.Heading = package.direction;
			if (package.OriginalData != null)
			{
				bool accOn = package.OriginalData.acc == 1;
				Measurement.Input = MF.SetBit(Measurement.Input, 1, accOn);
				General.InputObj.ACC = (accOn ? 1 : 0);
				General.Input = (accOn ? 1 : 0);
				SensorInfo sensorInfo = package.OriginalData.GpsEx?.SensorInfo;
				int sensorReserved2 = sensorInfo?.reserverd2 ?? 0;
				if (sensorInfo != null)
				{
					bool engineBit = MF.GetBit(sensorReserved2, 1);
					Measurement.Input = MF.SetBit(Measurement.Input, 5, engineBit);
					General.InputObj.Engine = (engineBit ? 1 : 0);
					bool airBit = MF.GetBit(sensorReserved2, 2);
					Measurement.Input = MF.SetBit(Measurement.Input, 4, airBit);
					General.InputObj.Air = (airBit ? 1 : 0);
				}
				else
				{
					Measurement.Input = MF.SetBit(Measurement.Input, 5, status: false);
					General.InputObj.Engine = 0;
					Measurement.Input = MF.SetBit(Measurement.Input, 4, status: false);
					General.InputObj.Air = 0;
				}
			}
			int ioStatus = ((package.OriginalData.GpsEx != null) ? package.OriginalData.GpsEx.SensorInfo.reserverd2 : 0);
			if (package.OriginalData.GpsEx != null)
			{
				Measurement.Input1 = ((package.OriginalData.GpsEx.SensorInfo.Sensor1 != Constants.ERROR_VALUE) ? package.OriginalData.GpsEx.SensorInfo.Sensor1 : 0);
				Measurement.Input2 = ((package.OriginalData.GpsEx.SensorInfo.Sensor2 != Constants.ERROR_VALUE) ? package.OriginalData.GpsEx.SensorInfo.Sensor2 : 0);
				Measurement.Input3 = ((package.OriginalData.GpsEx.SensorInfo.Sensor3 != Constants.ERROR_VALUE) ? package.OriginalData.GpsEx.SensorInfo.Sensor3 : 0);
				Measurement.Input4 = ((package.OriginalData.GpsEx.SensorInfo.Sensor4 != Constants.ERROR_VALUE) ? package.OriginalData.GpsEx.SensorInfo.Sensor4 : 0);
				Measurement.Input5 = ((package.OriginalData.GpsEx.SensorInfo.Sensor5 != Constants.ERROR_VALUE) ? package.OriginalData.GpsEx.SensorInfo.Sensor5 : 0);
				Measurement.Input6 = ((package.OriginalData.GpsEx.SensorInfo.Sensor6 != Constants.ERROR_VALUE) ? package.OriginalData.GpsEx.SensorInfo.Sensor6 : 0);
				Measurement.Input7 = ((package.OriginalData.GpsEx.SensorInfo.Sensor7 != Constants.ERROR_VALUE) ? package.OriginalData.GpsEx.SensorInfo.Sensor7 : 0);
				Measurement.Input8 = ((package.OriginalData.GpsEx.SensorInfo.Sensor8 != Constants.ERROR_VALUE) ? package.OriginalData.GpsEx.SensorInfo.Sensor8 : 0);
				Measurement.Input9 = package.OriginalData.GpsEx.SensorInfo.reserverd2;
				Measurement.Input10 = ((ioStatus == 2 || ioStatus == 3) ? 1 : 0);
				Measurement.Input11 = old.Input11;
				Measurement.Input12 = old.Input12;
				Measurement.Input13 = old.Input13;
				Measurement.Input14 = old.Input14;
				Measurement.Input15 = old.Input15;
				if (Measurement.Input1 == 0)
				{
					Measurement.Input1 = old.Input1;
				}
				if (Measurement.Input2 == 0)
				{
					Measurement.Input2 = old.Input2;
				}
				if (Measurement.Input3 == 0)
				{
					Measurement.Input3 = old.Input3;
				}
				if (Measurement.Input4 == 0)
				{
					Measurement.Input4 = old.Input4;
				}
				if (Measurement.Input5 == 0)
				{
					Measurement.Input5 = old.Input5;
				}
				if (Measurement.Input6 == 0)
				{
					Measurement.Input6 = old.Input6;
				}
				if (Measurement.Input7 == 0)
				{
					Measurement.Input7 = old.Input7;
				}
				if (Measurement.Input8 == 0)
				{
					Measurement.Input8 = old.Input8;
				}
			}
			else
			{
				Measurement.Input1 = old.Input1;
				Measurement.Input2 = old.Input2;
				Measurement.Input3 = old.Input3;
				Measurement.Input4 = old.Input4;
				Measurement.Input5 = old.Input5;
				Measurement.Input6 = old.Input6;
				Measurement.Input7 = old.Input7;
				Measurement.Input8 = old.Input8;
				Measurement.Input9 = old.Input9;
			}
			General.PowerOutStatus = 0;
			General.PowerVol = 12.0;
			General.BatteryVol = 12.0;
			General.BatteryPercent = 100.0;
			General.BatteryLevel = 100;
			General.BatteryIsCharged = false;
			General.MemoryType = 0;
			General.MemoryStatus = 0;
			General.Temperature = 30;
			General.Uptime = 0.0;
			if (NoGPS)
			{
				General.Status = Constants.DevStatus.LOST_GPS;
			}
			else
			{
				General.Status = ((package.speed == 0.0) ? Constants.DevStatus.STOPPED : Constants.DevStatus.RUNNING);
			}
			if (!PackageTypes.Contains(Constants.PackageType.GPS))
			{
				PackageTypes.Add(Constants.PackageType.GPS);
			}
			need_to_update = true;
			if (IsLog == 1)
			{
				Logger.PrintLog("ApplyKafkaSleepPackage IMEI `" + IMEI + "` success: " + package.dateTime.ToString("yyyy-MM-dd HH:mm:ss") + " - " + GPS.Latitude + "," + GPS.Longitude + " - Speed: " + GPS.Speed);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("ApplyKafkaSleepPackage IMEI `" + IMEI + "` error: " + ex.Message);
		}
	}

	public void ApplyKafkaSleepPackage(KafkaSleepPackage package, MeasurementModel old)
	{
		try
		{
			IMEI = package.deviceno;
			if (package.lat != 0.0 && package.lng != 0.0)
			{
				GPS.Latitude = package.lat;
				GPS.Longitude = package.lng;
				NoGPS = false;
			}
			else
			{
				NoGPS = true;
			}
			GPS.Altitude = package.altitude;
			GPS.Speed = package.speed;
			GPS.Address = package.address;
			Speed.Velocity = package.speed;
			GPS.Heading = package.direction;
			GeneralModel general = General;
			AddInfoHubModel originalData = package.OriginalData;
			general.Input = ((originalData != null && originalData.acc == 1) ? 1 : 0);
			SensorInfo sensorInfo = package.OriginalData?.GpsEx?.SensorInfo;
			int ioStatus = sensorInfo?.reserverd2 ?? 0;
			if (package.OriginalData?.GpsEx != null)
			{
				if (sensorInfo != null)
				{
					Measurement.Input1 = ((sensorInfo.Sensor1 != Constants.ERROR_VALUE) ? sensorInfo.Sensor1 : 0);
					Measurement.Input2 = ((sensorInfo.Sensor2 != Constants.ERROR_VALUE) ? sensorInfo.Sensor2 : 0);
					Measurement.Input3 = ((sensorInfo.Sensor3 != Constants.ERROR_VALUE) ? sensorInfo.Sensor3 : 0);
					Measurement.Input4 = ((sensorInfo.Sensor4 != Constants.ERROR_VALUE) ? sensorInfo.Sensor4 : 0);
					Measurement.Input5 = ((sensorInfo.Sensor5 != Constants.ERROR_VALUE) ? sensorInfo.Sensor5 : 0);
					Measurement.Input6 = ((sensorInfo.Sensor6 != Constants.ERROR_VALUE) ? sensorInfo.Sensor6 : 0);
					Measurement.Input7 = ((sensorInfo.Sensor7 != Constants.ERROR_VALUE) ? sensorInfo.Sensor7 : 0);
					Measurement.Input8 = ((sensorInfo.Sensor8 != Constants.ERROR_VALUE) ? sensorInfo.Sensor8 : 0);
					Measurement.Input9 = sensorInfo.reserverd2;
				}
				Measurement.Input10 = ((ioStatus == 2 || ioStatus == 3) ? 1 : 0);
				Measurement.Input11 = 0;
				Measurement.Input12 = 0;
				Measurement.Input13 = 0;
				Measurement.Input14 = 0;
				Measurement.Input15 = 0;
				if (Measurement.Input1 == 0)
				{
					Measurement.Input1 = old.Input1;
				}
				if (Measurement.Input2 == 0)
				{
					Measurement.Input2 = old.Input2;
				}
				if (Measurement.Input3 == 0)
				{
					Measurement.Input3 = old.Input3;
				}
				if (Measurement.Input4 == 0)
				{
					Measurement.Input4 = old.Input4;
				}
				if (Measurement.Input5 == 0)
				{
					Measurement.Input5 = old.Input5;
				}
				if (Measurement.Input6 == 0)
				{
					Measurement.Input6 = old.Input6;
				}
				if (Measurement.Input7 == 0)
				{
					Measurement.Input7 = old.Input7;
				}
				if (Measurement.Input8 == 0)
				{
					Measurement.Input8 = old.Input8;
				}
			}
			else
			{
				Measurement.Input1 = old.Input1;
				Measurement.Input2 = old.Input2;
				Measurement.Input3 = old.Input3;
				Measurement.Input4 = old.Input4;
				Measurement.Input5 = old.Input5;
				Measurement.Input6 = old.Input6;
				Measurement.Input7 = old.Input7;
				Measurement.Input8 = old.Input8;
				Measurement.Input9 = old.Input9;
			}
			General.PowerOutStatus = 0;
			General.PowerVol = 12.0;
			General.BatteryVol = 12.0;
			General.BatteryPercent = 100.0;
			General.BatteryLevel = 100;
			General.BatteryIsCharged = false;
			General.MemoryType = 0;
			General.MemoryStatus = 0;
			General.Temperature = 30;
			General.Uptime = 0.0;
			if (package.lat == 0.0 || package.lng == 0.0)
			{
				NoGPS = true;
			}
			else
			{
				NoGPS = false;
			}
			if (NoGPS)
			{
				General.Status = Constants.DevStatus.LOST_GPS;
			}
			else
			{
				General.Status = ((package.speed == 0.0) ? Constants.DevStatus.STOPPED : Constants.DevStatus.RUNNING);
			}
			if (!PackageTypes.Contains(Constants.PackageType.GPS))
			{
				PackageTypes.Add(Constants.PackageType.GPS);
			}
			need_to_update = true;
		}
		catch (Exception ex)
		{
			Logger.PrintError("ApplyKafkaSleepPackage IMEI `" + IMEI + "` error: " + ex.Message);
		}
	}

	public void ApplyKafkaCardPackage(KafkaCardPackage package, bool applyPosition = true)
	{
		IMEI = package.vehicleNumber;
		if (applyPosition)
		{
			if (package.gpsInfo.lat != 0.0 && package.gpsInfo.lng != 0.0)
			{
				GPS.Latitude = package.gpsInfo.lat;
				GPS.Longitude = package.gpsInfo.lng;
				NoGPS = false;
			}
			else
			{
				NoGPS = true;
			}
			GPS.Speed = package.gpsInfo.speed;
			GPS.Address = package.address;
			Speed.Velocity = package.gpsInfo.speed;
			GPS.Heading = (int)package.gpsInfo.direction;
		}
		Measurement.Odo2 = 0.0;
		Measurement.Odo3 = 0.0;
		Measurement.Odo4 = 0.0;
		Measurement.Odo5 = 0.0;
		General.PowerOutStatus = 0;
		General.PowerVol = 12.0;
		General.BatteryVol = 12.0;
		General.BatteryPercent = 100.0;
		General.BatteryLevel = 100;
		General.BatteryIsCharged = false;
		General.MemoryType = 0;
		General.MemoryStatus = 0;
		General.Temperature = 30;
		General.Uptime = 0.0;
		if (applyPosition)
		{
			if (NoGPS)
			{
				General.Status = Constants.DevStatus.LOST_GPS;
			}
			else
			{
				General.Status = ((GPS.Speed == 0.0) ? Constants.DevStatus.STOPPED : Constants.DevStatus.RUNNING);
			}
		}
		string driver_license = string.Empty;
		string driver_name = string.Empty;
		if (package.workType == 1)
		{
			driver_license = package.certNumber;
			driver_name = MF.RemoveUnicode(package.driverName);
		}
		else if (package.workType == 2)
		{
			driver_license = string.Empty;
			driver_name = string.Empty;
		}
		UpdateDriver(driver_license, driver_name, string.Empty);
		if (!PackageTypes.Contains(Constants.PackageType.GPS))
		{
			PackageTypes.Add(Constants.PackageType.GPS);
		}
		if (!PackageTypes.Contains(Constants.PackageType.Driver))
		{
			PackageTypes.Add(Constants.PackageType.Driver);
		}
		need_to_update = true;
	}

	public void ApplyKafkaDrivingPackage(KafkaDrivingStatusPackage package, bool applyPosition = true)
	{
		if (package.gpsInfo == null)
		{
			return;
		}
		if (applyPosition)
		{
			if (package.gpsInfo.lat != 0.0 && package.gpsInfo.lng != 0.0)
			{
				GPS.Latitude = package.gpsInfo.lat;
				GPS.Longitude = package.gpsInfo.lng;
				NoGPS = false;
			}
			else
			{
				NoGPS = true;
			}
			GPS.Altitude = package.gpsInfo.altitude;
			GPS.Speed = package.gpsInfo.speed;
			GPS.Address = package.address;
			Speed.Velocity = package.gpsInfo.speed;
		}
		if (General != null)
		{
			General.MemoryType = 0;
			General.MemoryStatus = 0;
			General.Temperature = 30;
			General.Uptime = 0.0;
		}
		if (Measurement != null)
		{
			Measurement.Odo2 = 0.0;
			Measurement.Odo3 = 0.0;
			Measurement.Odo4 = 0.0;
			Measurement.Odo5 = 0.0;
		}
		General.PowerOutStatus = 0;
		General.PowerVol = 12.0;
		General.BatteryVol = 12.0;
		General.BatteryPercent = 100.0;
		General.BatteryLevel = 100;
		General.BatteryIsCharged = false;
		if (applyPosition)
		{
			if (NoGPS)
			{
				General.Status = Constants.DevStatus.LOST_GPS;
			}
			else
			{
				General.Status = ((GPS.Speed == 0.0) ? Constants.DevStatus.STOPPED : Constants.DevStatus.RUNNING);
			}
		}
		package.driverName = MF.RemoveUnicode(package.driverName);
		UpdateDriver(package.driverCard, package.driverName, string.Empty);
		if (!PackageTypes.Contains(Constants.PackageType.GPS))
		{
			PackageTypes.Add(Constants.PackageType.GPS);
		}
		if (!PackageTypes.Contains(Constants.PackageType.Driver))
		{
			PackageTypes.Add(Constants.PackageType.Driver);
		}
		need_to_update = true;
	}

	public void ApplyAithingsGPSPackage(AIthingsGPSPackage package, bool applyPosition = true)
	{
		if (!string.IsNullOrEmpty(package.imei))
		{
			IMEI = package.imei;
		}
		if (applyPosition)
		{
			if (package.lat != 0.0 && package.lon != 0.0)
			{
				GPS.Latitude = package.lat;
				GPS.Longitude = package.lon;
				NoGPS = false;
			}
			else
			{
				NoGPS = true;
			}
			GPS.Speed = package.speed;
			GPS.Heading = package.heading;
			General.Satellite = package.satellite;
			if (NoGPS)
			{
				General.Status = Constants.DevStatus.LOST_GPS;
			}
			else if (GPS.Speed > 0.0)
			{
				General.Status = Constants.DevStatus.RUNNING;
			}
			else
			{
				General.Status = Constants.DevStatus.STOPPED;
			}
		}
		if (!PackageTypes.Contains(Constants.PackageType.GPS))
		{
			PackageTypes.Add(Constants.PackageType.GPS);
		}
		need_to_update = true;
	}

	public void ApplyAithingsGeneralPackage(AithingsGeneralPackage package)
	{
		if (!string.IsNullOrEmpty(package.imei))
		{
			IMEI = package.imei;
		}
		General.PowerVol = package.power_voltage;
		General.BatteryVol = package.battery_voltage;
		General.Input = package.acc;
		General.InputObj.ACC = package.acc;
		General.InputObj.Door = package.door;
		General.InputObj.Ben = package.ben;
		General.InputObj.Air = package.air;
		General.InputObj.Engine = package.engine;
		General.InputObj.Power = package.power_status;
		Measurement.Input = package.acc;
		Measurement.Input10 = General.InputObj.Engine;
		Measurement.Input11 = General.InputObj.Air;
		Measurement.Input12 = General.InputObj.Ben;
		Measurement.Input13 = General.InputObj.Door;
		General.BatteryIsCharged = package.power_status != 1;
		General.MemoryStatus = package.memory_status;
		General.GSMSignal = package.gsm_signal;
		General.GsmLevel = MF.ParseGsmPercent(General.GSMSignal);
		General.Uptime = package.uptime;
		General.BatteryPercent = MF.ParseBatteryPercentFromVoltage(General.BatteryVol);
		if (!PackageTypes.Contains(Constants.PackageType.General))
		{
			PackageTypes.Add(Constants.PackageType.General);
		}
		need_to_update = true;
	}

	public void ApplyAithingsMeasurePackage(AithingsMeasurementPackage package)
	{
		if (!package.IsAllInputsZero())
		{
			if (!string.IsNullOrEmpty(package.imei))
			{
				IMEI = package.imei;
			}
			if (!PackageTypes.Contains(Constants.PackageType.Measurement))
			{
				PackageTypes.Add(Constants.PackageType.Measurement);
			}
			Measurement.Input1 = package.input1;
			Measurement.Input2 = package.input2;
			Measurement.Input3 = package.input3;
			Measurement.Input4 = package.input4;
			Measurement.Input5 = package.input5;
			Measurement.Input6 = package.input6;
			Measurement.Input7 = package.input7;
			Measurement.Input8 = package.input8;
			Measurement.Input9 = package.input9;
			Measurement.Input14 = package.input14;
			Measurement.Input15 = package.input15;
			need_to_update = true;
		}
	}

	public void ApplyAithingsDriverPackage(AithingsDriverPackage package)
	{
		if (!string.IsNullOrEmpty(package.imei))
		{
			IMEI = package.imei;
		}
		if (!PackageTypes.Contains(Constants.PackageType.Driver))
		{
			PackageTypes.Add(Constants.PackageType.Driver);
		}
		UpdateDriver(package.driver_license, package.driver_name, string.Empty);
		need_to_update = true;
	}

	public void ApplyAithingsSpeedPackage(AithingsSpeedPackage package)
	{
		if (!string.IsNullOrEmpty(package.imei))
		{
			IMEI = package.imei;
		}
		GPS.Speed = package.speed;
		Speed.HistorySpeed = package.history;
		Speed.Velocity = package.speed;
		if (!PackageTypes.Contains(Constants.PackageType.Speed))
		{
			PackageTypes.Add(Constants.PackageType.Speed);
		}
		need_to_update = true;
	}

	public void ApplyTCTTrackingPackage(TCTDeviceTracking package)
	{
		if (!string.IsNullOrEmpty(package.VehiclePlate))
		{
			NumberPlate = package.VehiclePlate;
		}
		if (package.Latitude != 0.0 && package.Longitude != 0.0)
		{
			GPS.Latitude = package.Latitude;
			GPS.Longitude = package.Longitude;
			NoGPS = false;
		}
		else
		{
			NoGPS = true;
		}
		GPS.Speed = package.Speed;
		GPS.Heading = package.Direction * 45;
		GPS.Distance = package.TotalKm;
		switch (package.State)
		{
		case 1:
			General.InputObj.ACC = 0;
			General.InputObj.Engine = 0;
			break;
		case 2:
			General.InputObj.ACC = 1;
			General.InputObj.Engine = 1;
			break;
		case 5:
			NoGPS = true;
			break;
		}
		if (package.DoorClosed)
		{
			General.InputObj.Door = 0;
		}
		else
		{
			General.InputObj.Door = 1;
		}
		Measurement.Input10 = General.InputObj.Engine;
		Measurement.Input11 = 0;
		Measurement.Input12 = 0;
		Measurement.Input13 = General.InputObj.Door;
		if (package.LstTemperature == null)
		{
			package.LstTemperature = new List<double>();
		}
		for (int j = 0; j < package.LstTemperature.Count && j != 4; j++)
		{
			int inputValue2 = (int)(package.LstTemperature[j] * 100.0);
			switch (j)
			{
			case 0:
				Measurement.Input1 = inputValue2;
				break;
			case 1:
				Measurement.Input2 = inputValue2;
				break;
			case 2:
				Measurement.Input3 = inputValue2;
				break;
			case 3:
				Measurement.Input4 = inputValue2;
				break;
			}
		}
		for (int i = 0; i < package.Fuels.Count && i != 4; i++)
		{
			int inputValue = (int)(package.Fuels[i].Litters * 100.0);
			switch (i)
			{
			case 0:
				Measurement.Input5 = inputValue;
				break;
			case 1:
				Measurement.Input6 = inputValue;
				break;
			case 2:
				Measurement.Input7 = inputValue;
				break;
			case 3:
				Measurement.Input8 = inputValue;
				break;
			}
		}
		if (package.DriverLicense == "LAI XE DANG XUAT")
		{
			package.DriverLicense = string.Empty;
		}
		if (package.DriverName == "LAI XE DANG XUAT")
		{
			package.DriverName = string.Empty;
		}
		UpdateDriver(package.DriverLicense, package.DriverName, string.Empty);
		if (NoGPS)
		{
			General.Status = Constants.DevStatus.LOST_GPS;
		}
		else if (GPS.Speed > 0.0)
		{
			General.Status = Constants.DevStatus.RUNNING;
		}
		else
		{
			General.Status = Constants.DevStatus.STOPPED;
		}
		if (!PackageTypes.Contains(Constants.PackageType.GPS))
		{
			PackageTypes.Add(Constants.PackageType.GPS);
		}
		if (!PackageTypes.Contains(Constants.PackageType.General))
		{
			PackageTypes.Add(Constants.PackageType.General);
		}
		if (!PackageTypes.Contains(Constants.PackageType.Measurement))
		{
			PackageTypes.Add(Constants.PackageType.Measurement);
		}
		if (!PackageTypes.Contains(Constants.PackageType.Driver))
		{
			PackageTypes.Add(Constants.PackageType.Driver);
		}
		need_to_update = true;
	}

	public void ApplyTrackingVNPackage(TrackingvnPackage package)
	{
		NumberPlate = package.TrackName;
		if (package.La != 0.0 && package.Lo != 0.0)
		{
			GPS.Latitude = package.La;
			GPS.Longitude = package.Lo;
			NoGPS = false;
		}
		else
		{
			NoGPS = true;
		}
		string vstr = package.V.ToLower().Replace(" km/h", "");
		if (int.TryParse(vstr, out var speed))
		{
			GPS.Speed = speed;
		}
		else
		{
			GPS.Speed = 0.0;
		}
		GPS.Heading = package.R;
		TrackingVNDeviceState state = new TrackingVNDeviceState(package.S);
		General.InputObj.ACC = state.IGNITION;
		General.InputObj.Engine = state.ENGINE;
		General.InputObj.Power = state.POWER;
		General.InputObj.Air = state.AIR_CONDITION;
		General.InputObj.Ben = state.BEN;
		General.InputObj.Door = state.DOOR;
		Measurement.Input10 = General.InputObj.Engine;
		Measurement.Input11 = General.InputObj.Air;
		Measurement.Input12 = General.InputObj.Ben;
		Measurement.Input13 = General.InputObj.Door;
		if (package.temps == null)
		{
			package.temps = new List<TrackingvnTempInfo>();
		}
		for (int j = 0; j < package.temps.Count && j != 4; j++)
		{
			int inputValue2 = (int)package.temps[j].Temp.GetValueOrDefault();
			switch (j)
			{
			case 0:
				Measurement.Input1 = inputValue2;
				break;
			case 1:
				Measurement.Input2 = inputValue2;
				break;
			case 2:
				Measurement.Input3 = inputValue2;
				break;
			case 3:
				Measurement.Input4 = inputValue2;
				break;
			}
		}
		if (package.Fuel == null)
		{
			package.Fuel = new List<TrackingvnFuelInfo>();
		}
		for (int i = 0; i < package.Fuel.Count && i != 4; i++)
		{
			int inputValue = (int)(package.Fuel[i].Fuel * 100.0);
			switch (i)
			{
			case 0:
				Measurement.Input5 = inputValue;
				break;
			case 1:
				Measurement.Input6 = inputValue;
				break;
			case 2:
				Measurement.Input7 = inputValue;
				break;
			case 3:
				Measurement.Input8 = inputValue;
				break;
			}
		}
		if (string.IsNullOrEmpty(package.License))
		{
			package.License = string.Empty;
		}
		if (string.IsNullOrEmpty(package.Driver))
		{
			package.Driver = string.Empty;
		}
		if (string.IsNullOrEmpty(package.RFID_TAGS))
		{
			package.RFID_TAGS = string.Empty;
		}
		UpdateDriver(package.License, package.Driver, package.RFID_TAGS);
		if (NoGPS)
		{
			General.Status = Constants.DevStatus.LOST_GPS;
		}
		else if (GPS.Speed > 0.0)
		{
			General.Status = Constants.DevStatus.RUNNING;
		}
		else
		{
			General.Status = Constants.DevStatus.STOPPED;
		}
		if (!PackageTypes.Contains(Constants.PackageType.GPS))
		{
			PackageTypes.Add(Constants.PackageType.GPS);
		}
		if (!PackageTypes.Contains(Constants.PackageType.General))
		{
			PackageTypes.Add(Constants.PackageType.General);
		}
		if (!PackageTypes.Contains(Constants.PackageType.Measurement))
		{
			PackageTypes.Add(Constants.PackageType.Measurement);
		}
		if (!PackageTypes.Contains(Constants.PackageType.Driver))
		{
			PackageTypes.Add(Constants.PackageType.Driver);
		}
		need_to_update = true;
	}

	public void CalculateGPSData(DeviceInfo last_package)
	{
		if (GPS.Latitude == 0.0 || GPS.Longitude == 0.0 || last_package.GPS.Latitude == 0.0 || last_package.GPS.Longitude == 0.0)
		{
			return;
		}
		if (last_package.LastTimeCalculateGPS == 0L)
		{
			last_package.LastTimeCalculateGPS = last_package.TimestampUTC;
		}
		LastTimeCalculateGPS = TimestampUTC;
		double deltaTimeInSecond = LastTimeCalculateGPS - last_package.LastTimeCalculateGPS;
		double deltaTimeInMinute = deltaTimeInSecond / 60.0;
		if (!NoGPS)
		{
			General.Status = ((!(GPS.Speed > 0.0)) ? Constants.DevStatus.STOPPED : Constants.DevStatus.RUNNING);
		}
		else
		{
			General.Status = Constants.DevStatus.LOST_GPS;
			if (IsLog == 1)
			{
				Logger.PrintError("Device " + IMEI + " - GPS lost at " + DateTime.ToString("yyyy-MM-dd HH:mm:ss"));
			}
		}
		switch (last_package.General.Status)
		{
		case Constants.DevStatus.RUNNING:
		{
			double distance = MF.CalcDistance(last_package.GPS.Latitude, last_package.GPS.Longitude, GPS.Latitude, GPS.Longitude);
			double speed = distance / (deltaTimeInSecond / 3600.0);
			if (speed < (double)Config.MaxSpeed)
			{
				if (deltaTimeInSecond < (double)Constants.timeResetDriving)
				{
					GPS.Distance = distance;
					LastData.TodayDistance += distance;
					LastData.TodayMoving += deltaTimeInMinute;
					if (!string.IsNullOrEmpty(Driver.driver_license))
					{
						Driver.today_driving_time += (decimal)deltaTimeInMinute;
						Driver.week_driving_time += (decimal)deltaTimeInMinute;
						Driver.lasttime_driving_utc = TimestampUTC;
						Driver.current_driving_time += (decimal)deltaTimeInMinute;
					}
					if (!string.IsNullOrEmpty(Driver.driver_license) && !string.IsNullOrEmpty(Driver.previous_driver_license) && DataPool.driverLogouts.ContainsKey(Driver.previous_driver_license) && Driver.current_driving_time * 60m > (decimal)Constants.timeResetDriving && Driver.lasttime_driving_utc > 0)
					{
						DataPool.driverLogouts[Driver.previous_driver_license].ResetCurrentDrivingTime();
						DataPool.driverLogouts[Driver.previous_driver_license].need_to_update = true;
					}
				}
				SpeedViolationCheck(last_package);
			}
			if (IsLog == 1)
			{
				if (speed > (double)Config.MaxSpeed)
				{
					Console.ForegroundColor = ConsoleColor.Red;
				}
				else
				{
					Console.ForegroundColor = ConsoleColor.Green;
				}
				Program.WriteLine($"Device {IMEI} - Speed: {speed} - MaxSpeed: {Config.MaxSpeed} - Distance: {distance} - Time: {DateTime.ToString("yyyy-MM-dd HH:mm:ss")} - Status: {General.Status} - deltaTimeInSecond: {deltaTimeInSecond}");
				Console.ForegroundColor = ConsoleColor.White;
			}
			break;
		}
		case Constants.DevStatus.STOPPED:
			LastData.TodayStopped += deltaTimeInMinute;
			break;
		}
	}

	public void CalculateDrivingData(DeviceInfo prevDeviceState)
	{
		IndentifyDeviceStatus();
		double deltaTime = MF.CalMinute(prevDeviceState.DateTime, DateTime);
		if (deltaTime * 60.0 > (double)Constants.timeResetDriving)
		{
			deltaTime = 0.0;
		}
		LastData.StatusDuration += deltaTime;
		if (!string.IsNullOrEmpty(Driver.driver_license))
		{
			if (General.Status == Constants.DevStatus.RUNNING && (prevDeviceState.General.Status == Constants.DevStatus.LOST_GPS || prevDeviceState.General.Status == Constants.DevStatus.LOST_GPRS) && LastData.StatusDuration * 60.0 < (double)Constants.timeResetDriving)
			{
				Driver.today_driving_time += (decimal)LastData.StatusDuration;
				Driver.week_driving_time += (decimal)LastData.StatusDuration;
				Driver.current_driving_time += (decimal)LastData.StatusDuration;
			}
			if (TimestampUTC - Driver.lasttime_driving_utc > Constants.timeResetDriving)
			{
				Driver.ResetCurrentDrivingTime();
			}
			DrivingTimeOver4hCheck();
		}
		if (prevDeviceState.General.Status == Constants.DevStatus.STOPPED && LastData.StatusDuration * 60.0 > (double)Constants.TIME_CHECK_STOP)
		{
			if (General.Status == Constants.DevStatus.RUNNING)
			{
				LastData.NumberOfStopTime++;
			}
			if (!string.IsNullOrEmpty(Driver.driver_license))
			{
				Driver.ResetCurrentDrivingTime();
			}
		}
		if (General.Status != prevDeviceState.General.Status)
		{
			LastData.StatusDuration = 0.03;
			LastData.StartStatusTS = TimestampUTC;
		}
		if (LastData.StartStatusTS == 0L)
		{
			LastData.StartStatusTS = TimestampUTC;
		}
		if (prevDeviceState.General.InputObj.ACC == 1)
		{
			LastData.TodayEngineOn += deltaTime * 60.0;
			if (prevDeviceState.General.Status == Constants.DevStatus.STOPPED)
			{
				LastData.TodayEngineOnStop += deltaTime * 60.0;
			}
		}
		if (prevDeviceState.General.InputObj.ACC == 0 && General.InputObj.ACC == 1 && General.Status == Constants.DevStatus.STOPPED)
		{
			LastData.StartEngineOnStopTS = TimestampUTC;
		}
		if (General.InputObj.ACC == 0 || General.Status == Constants.DevStatus.RUNNING)
		{
			LastData.StartEngineOnStopTS = 0L;
		}
		if (LastData.TodayDistance < 0.0)
		{
			LastData.TodayDistance = 0.0;
		}
		if (Driver.today_driving_time < 0m)
		{
			Driver.today_driving_time = 0m;
		}
		if (LastData.TodayEngineOn < 0.0)
		{
			LastData.TodayEngineOn = 0.0;
		}
		if (LastData.TodayEngineOnStop < 0.0)
		{
			LastData.TodayEngineOnStop = 0.0;
		}
		if (LastData.TodayMoving < 0.0)
		{
			LastData.TodayMoving = 0.0;
		}
		if (LastData.StatusDuration < 0.0)
		{
			LastData.StatusDuration = 0.0;
		}
		if (Driver.current_driving_time < 0m)
		{
			Driver.current_driving_time = 0m;
		}
	}

	public void SpeedViolationCheck(DeviceInfo last_package)
	{
		if (GPS.Speed > (double)TransportType.MaxSpeed)
		{
			if (last_package.GPS.Speed <= (double)TransportType.MaxSpeed)
			{
				LastData.StartSpeedViolationTS = TimestampUTC;
			}
			if (!LastData.IsRecordedSpeedViolation && LastData.StartSpeedViolationTS != 0L && TimestampUTC - LastData.StartSpeedViolationTS > Constants.TIME_CHECK_SPEED_VIOLATION)
			{
				LastData.NumberOfSpeedViolations++;
				LastData.IsRecordedSpeedViolation = true;
			}
		}
		else
		{
			LastData.IsRecordedSpeedViolation = false;
			LastData.StartSpeedViolationTS = 0L;
		}
	}

	public void UpdateDriver(string license, string name, string rfid_tag)
	{
		license = license.Replace("'", "").Replace("`", "");
		name = name.Replace("'", "").Replace("`", "");
		rfid_tag = rfid_tag.Replace("'", "").Replace("`", "");
		if (string.IsNullOrEmpty(license) && !string.IsNullOrWhiteSpace(rfid_tag) && !TryResolveDriverFromRfid(ref rfid_tag, out license, out name))
		{
			return;
		}
		if (string.IsNullOrEmpty(license) && !string.IsNullOrEmpty(DefaultDriverCode))
		{
			license = DefaultDriverCode;
		}
		if (string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(DefaultDriverName))
		{
			name = DefaultDriverName;
		}
		if (license != Driver.driver_license)
		{
			if (!string.IsNullOrEmpty(Driver.driver_license))
			{
				DriverModel clone = Driver.Clone();
				clone.last_logout_at = DateTime;
				clone.need_to_update = true;
				ZDriver zdriver2 = new ZDriver(this, Constants.DriverAction.LOGOUT);
				clone.zdrivers.Add(zdriver2);
				DataPool.driverLogouts[clone.driver_license] = clone;
				Driver = new DriverModel();
				Driver.previous_driver_license = Driver.driver_license;
			}
			if (!string.IsNullOrEmpty(license))
			{
				if (DataPool.driverLogouts.ContainsKey(license))
				{
					DriverModel driver = DataPool.driverLogouts[license];
					driver.driver_name = name;
					driver.previous_driver_license = (string.IsNullOrEmpty(Driver.driver_license) ? Driver.previous_driver_license : Driver.driver_license);
					driver.last_login_at = DateTime;
					driver.CheckAndResetWhileLogin(DateTime);
					driver.need_to_update = true;
					ZDriver zdriver = new ZDriver(this, Constants.DriverAction.LOGIN);
					zdriver.driver_license = driver.driver_license;
					zdriver.driver_name = driver.driver_name;
					zdriver.driver_rfid = driver.rfid_tag;
					driver.zdrivers.Add(zdriver);
					Driver = driver.Clone();
				}
				else
				{
					Driver = new DriverModel(license, name, rfid_tag);
				}
			}
		}
		else
		{
			Driver.driver_name = name;
			Driver.rfid_tag = rfid_tag;
		}
	}

	private static bool TryResolveDriverFromRfid(ref string rfid_tag, out string license, out string name)
	{
		license = string.Empty;
		name = string.Empty;
		rfid_tag = rfid_tag.Trim();
		if (!DriverRfidCache.TryGetDriverName(rfid_tag, out string driverName))
		{
			return false;
		}
		license = rfid_tag;
		name = driverName.Replace("'", "").Replace("`", "");
		return true;
	}

	public void DrivingTimeOver4hCheck()
	{
		if (Driver.current_driving_time > (decimal)(Constants.MAX_ALLOW_DRIVING_CONTINUS_TIME / 60))
		{
			if (Driver.is_driving_over4h == 0)
			{
				Driver.is_driving_over4h = 1;
				Driver.today_drivingover4h_no++;
			}
			Driver.today_drivingover4h_time += Driver.current_driving_time - (decimal)(Constants.MAX_ALLOW_DRIVING_CONTINUS_TIME / 60);
		}
		else
		{
			Driver.is_driving_over4h = 0;
		}
	}

	public void CheckResetSummary(DeviceInfo prevPackage)
	{
		if (DateTime.ToString("yyyy-MM-dd") != prevPackage.DateTime.ToString("yyyy-MM-dd"))
		{
			LastData.ResetSummaryToday();
			Driver.ResetSummayToDay();
		}
		Calendar calendar = CultureInfo.CurrentCulture.Calendar;
		int currentWeek = calendar.GetWeekOfYear(DateTime, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
		int previousWeek = calendar.GetWeekOfYear(prevPackage.DateTime, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
		if (currentWeek != previousWeek)
		{
			Driver.ResetSummayWeek();
		}
	}

	public void ReCalculateTodayStats()
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		if (LastData.LastRecalculateTodayStats.HasValue && (gmt7Now - LastData.LastRecalculateTodayStats.Value).TotalHours < 1.0)
		{
			return;
		}
		double total_distance = 0.0;
		double today_moving = 0.0;
		List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(Id, gmt7Now.Date, gmt7Now);
		zdatas = MF.FilterAnomalousPoints(zdatas);
		for (int i = 0; i < zdatas.Count - 1; i++)
		{
			ZData zdata = zdatas[i];
			ZData zdata_next = zdatas[i + 1];
			TimeSpan difTime = zdata_next.timestamp - zdata.timestamp;
			double deltaTimeInMinute = difTime.TotalMinutes;
			double distance = MF.CalcDistance(zdata_next.latitude, zdata_next.longitude, zdata.latitude, zdata.longitude);
			double speed = distance / (difTime.TotalSeconds / 3600.0);
			if (speed <= (double)Config.MaxSpeed)
			{
				total_distance += distance;
				if (speed > 0.0)
				{
					today_moving += deltaTimeInMinute;
				}
			}
		}
		LastData.TodayDistance = total_distance;
		LastData.TodayMoving = today_moving;
		LastData.LastRecalculateTodayStats = gmt7Now;
		need_to_update = true;
	}

	public void ApplyStateFromZdata(ZData zdata)
	{
		GPS.Latitude = zdata.latitude;
		GPS.Longitude = zdata.longitude;
		GPS.Speed = zdata.speed;
		GPS.Heading = zdata.direction;
		GPS.Altitude = zdata.altitude;
		GPS.Mileage = zdata.mileage;
		NoGPS = zdata.latitude == 0.0 && zdata.longitude == 0.0;
		General.Status = (Constants.DevStatus)zdata.status;
		General.Satellite = zdata.satellites;
		General.GSMSignal = zdata.gsm_signal;
		General.GsmLevel = zdata.gsm_level;
		General.PowerVol = zdata.power_voltage;
		General.BatteryVol = zdata.battery_voltage;
		General.BatteryPercent = zdata.battery_percent;
		General.BatteryLevel = zdata.battery_level;
		General.BatteryIsCharged = zdata.battery_ischarged == 1;
		General.MemoryType = zdata.memory_type;
		General.MemoryStatus = zdata.memory_status;
		General.Temperature = zdata.device_temperature;
		General.Uptime = zdata.device_uptime;
		General.Input = zdata.input;
		Measurement.Input1 = zdata.input1;
		Measurement.Input2 = zdata.input2;
		Measurement.Input3 = zdata.input3;
		Measurement.Input4 = zdata.input4;
		Measurement.Input5 = zdata.input5;
		Measurement.Input6 = zdata.input6;
		Measurement.Input7 = zdata.input7;
		Measurement.Input8 = zdata.input8;
		Measurement.Input9 = zdata.input9;
		Measurement.Input10 = zdata.input10;
		Measurement.Input11 = zdata.input11;
		Measurement.Input12 = zdata.input12;
		Measurement.Input13 = zdata.input13;
		Measurement.Input14 = zdata.input14;
		Measurement.Input15 = zdata.input15;
		Measurement.Odo1 = zdata.odo1;
		Measurement.Odo2 = zdata.odo2;
		Measurement.Odo3 = zdata.odo3;
		Measurement.Odo4 = zdata.odo4;
		Measurement.Odo5 = zdata.odo5;
		LastData.TodayDistance = zdata.today_distance;
		LastData.TodayMoving = zdata.today_move_duration;
		LastData.StatusDuration = zdata.status_duration;
		LastData.Mileage = zdata.mileage;
		LastData.StartStatusTS = zdata.timestamp_utc;
		DateTime = zdata.timestamp;
		Date = zdata.timestamp.ToString("ddMMyy");
		Time = zdata.timestamp.ToString("HHmmss");
		TimestampUTC = zdata.timestamp_utc;
		UpdateTimeUTC = zdata.updatetime_utc;
		DateTimeValue = new DateTimeOffset(zdata.timestamp).ToUnixTimeSeconds();
		LastTimeCalculateGPS = zdata.timestamp_utc;
		Driver.driver_license = zdata.driver_code ?? string.Empty;
		if (string.IsNullOrEmpty(zdata.driver_info))
		{
			return;
		}
		try
		{
			DriverInfo driverInfo = JsonConvert.DeserializeObject<DriverInfo>(zdata.driver_info);
			if (driverInfo != null)
			{
				Driver.driver_name = driverInfo.Name;
			}
		}
		catch
		{
		}
	}

	public DeviceInfo Clone()
	{
		DeviceInfo clone = (DeviceInfo)MemberwiseClone();
		clone.PackageTypes = new List<Constants.PackageType>(PackageTypes);
		clone.TransportType = TransportType.Clone();
		clone.Config = Config.Clone();
		clone.Alerts = Alerts.Select((AlertModel a) => a.Clone()).ToList();
		clone.AlertSummary = AlertSummary.Clone();
		clone.User = User.Clone();
		clone.PhotoInfo = PhotoInfo.Clone();
		clone.Driver = Driver.Clone();
		clone.Measurement = Measurement.Clone();
		clone.General = General.Clone();
		clone.GPS = GPS.Clone();
		clone.Speed = Speed.Clone();
		clone.LastData = LastData.Clone();
		clone.Utilities = Utilities.Clone();
		clone.Sensors = new Dictionary<long, DeviceSensor>(Sensors);
		clone.ValidMeasurement = ValidMeasurement.Clone();
		return clone;
	}

	public string ToSQLUpdateVinNumber()
	{
		string ccid = Utilities.Obd.VinNumber;
		if (ccid.Length > 19)
		{
			ccid = ccid.Substring(0, 19);
		}
		string tableName = "tbl_devices";
		return $"UPDATE `{tableName}` set vin_no = '{ccid}' where imei = '{IMEI}'";
	}

	public string ToUpsertDriverInfoQuery()
	{
		return $"INSERT INTO `tbl_drivers` (drivercode, device_id, username, rfid_tag, licensenumber, drivername, groupid, last_id) \r\n                                            VALUES ('{Driver.driver_license}', {Id}, '{User.UserName}', '{Driver.rfid_tag}', '{Driver.driver_license}', '{Driver.driver_name}', {0}, {LastData.Id}) ON DUPLICATE KEY UPDATE `device_id` = VALUES(device_id), `rfid_tag` = VALUES(rfid_tag), `licensenumber` = VALUES(licensenumber), `drivername` = VALUES(drivername)";
	}

	public string BuildSQLLastDataRowQuery()
	{
		MeasurementModel measurementForLastData = ((UseLastValidSensor == 1) ? ValidMeasurement : Measurement);
		long lastRecalculateTodayStatsUtc = (LastData.LastRecalculateTodayStats.HasValue ? new DateTimeOffset(LastData.LastRecalculateTodayStats.Value.AddHours(-7.0), TimeSpan.Zero).ToUnixTimeSeconds() : 0);
		return string.Format("({0},'{1}',{2},'{3}',{4},{5},'{6}','{7}',{8},{9},{10},{11},{12},{13},'{14}',{15},{16},{17},{18},{19},{20},{21},{22},{23},{24},{25},{26},{27},{28},{29},{30},{31},{32},{33},{34},{35},{36},{37},{38},{39},{40},{41},{42},{43},{44},{45},{46},{47},{48},{49},{50},{51},{52},{53},{54},{55},{56},{57},{58},{59},'{60}','{61}',{62},'{63}','{64}',{65},{66},{67},{68},{69},{70},{71},'{72}')", Id, WPMySqlHelper.PreventInjection(IMEI), User.Id, WPMySqlHelper.PreventInjection(User.UserName), TimestampUTC, UpdateTimeUTC, WPMySqlHelper.PreventInjection(DateTime.ToString("yyyy-MM-dd HH:mm:ss")), WPMySqlHelper.PreventInjection(DateTime.UnixEpoch.AddSeconds(UpdateTimeUTC).AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss")), GPS.Latitude, GPS.Longitude, GPS.Altitude, General.Satellite, GPS.Speed, GPS.Heading, WPMySqlHelper.PreventInjection(GPS.Address), General.GSMSignal, General.GsmLevel, measurementForLastData.Input1, measurementForLastData.Input2, measurementForLastData.Input3, measurementForLastData.Input4, measurementForLastData.Input5, measurementForLastData.Input6, measurementForLastData.Input7, measurementForLastData.Input8, Measurement.Input9, Measurement.Input10, Measurement.Input11, Measurement.Input12, Measurement.Input13, Measurement.Input14, Measurement.Input15, Measurement.Odo1, Measurement.Odo2, Measurement.Odo3, Measurement.Odo4, Measurement.Odo5, General.PowerOutStatus, General.PowerVol, General.BatteryVol, General.BatteryPercent, General.BatteryLevel, General.BatteryIsCharged, General.MemoryType, General.MemoryStatus, General.Temperature, General.Uptime, (int)General.Status, LastData.StatusDuration, LastData.TodayDistance, LastData.TodayMoving, Driver.today_driving_time, Driver.current_driving_time, Driver.today_drivingover4h_time, Driver.lasttime_driving_utc, Driver.week_driving_time, LastData.NumberOfStopTime, LastData.NumberOfSpeedViolations, General.Input, GPS.Mileage, WPMySqlHelper.PreventInjection(Driver.driver_license), WPMySqlHelper.PreventInjection(Driver.previous_driver_license), LastData.Geofence.Id, WPMySqlHelper.PreventInjection(Speed.HistorySpeed), WPMySqlHelper.PreventInjection(Driver.driver_name), LastData.TodayEngineOn, LastData.TodayEngineOnStop, LastData.StartStatusTS, LastData.StartEngineOnStopTS, HistoryTransfering, need_firmware_update, lastRecalculateTodayStatsUtc, WPMySqlHelper.PreventInjection(Driver.rfid_tag));
	}

	public string BuildSQLLastDataValues()
	{
		string oneRowQueryTemplate = " ( @device_id,@device_imei,@user_id,@username,@timestamp_utc,@updatetime_utc,@trktime,@updatetime, @latitude,@longitude,@altitude,@satellites,@speed,@direction,@address,@gsm_signal,@gsm_level, @input1,@input2,@input3,@input4,@input5, @input6,@input7,@input8,@input9,@input_10, @input_11,@input_12,@input_13,@input_14,@input_15, @odo1,@odo2,@odo3,@odo4,@odo5,  @power_out_status,@power_voltage,@battery_voltage,@battery_percent,@battery_level,@battery_ischarged, @memory_type,@memory_status,@device_temperature,@device_uptime, @status,@status_duration,@today_distance,@today_move_duration, @today_driving_total,@today_driving_current,@today_driving_over4h, @input,@mileage,@drivercode, @pre_drivercode,@geofence_id,@history_speed, @obd_info,@driver_name,@driver_info, @today_engine_on,@today_onstop_engine,@start_status_ts,@start_engine_on_stop_ts, @week_driving_total,@today_stop_count,@today_number_speed_violations,@history_transfering )";
		MySqlCommand command = new MySqlCommand();
		command.CommandText = oneRowQueryTemplate;
		command.Parameters.Add("@device_id", MySqlDbType.String).Value = Id;
		command.Parameters.Add("@device_imei", MySqlDbType.String).Value = IMEI;
		command.Parameters.Add("@user_id", MySqlDbType.Int64).Value = User.Id;
		command.Parameters.Add("@username", MySqlDbType.String).Value = User.UserName;
		command.Parameters.Add("@timestamp_utc", MySqlDbType.Int64).Value = TimestampUTC;
		command.Parameters.Add("@updatetime_utc", MySqlDbType.Int64).Value = UpdateTimeUTC;
		command.Parameters.Add("@trktime", MySqlDbType.String).Value = DateTime.ToString("yyyy-MM-dd HH:mm:ss");
		command.Parameters.Add("@updatetime", MySqlDbType.String).Value = DateTime.UnixEpoch.AddSeconds(UpdateTimeUTC).AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss");
		command.Parameters.Add("@latitude", MySqlDbType.Double).Value = GPS.Latitude;
		command.Parameters.Add("@longitude", MySqlDbType.Double).Value = GPS.Longitude;
		command.Parameters.Add("@altitude", MySqlDbType.Double).Value = GPS.Altitude;
		command.Parameters.Add("@satellites", MySqlDbType.Int32).Value = General.Satellite;
		command.Parameters.Add("@speed", MySqlDbType.Double).Value = GPS.Speed;
		command.Parameters.Add("@direction", MySqlDbType.Int32).Value = GPS.Heading;
		command.Parameters.Add("@address", MySqlDbType.String).Value = GPS.Address;
		command.Parameters.Add("@gsm_signal", MySqlDbType.Int32).Value = General.GSMSignal;
		command.Parameters.Add("@gsm_level", MySqlDbType.Int32).Value = General.GsmLevel;
		command.Parameters.Add("@input1", MySqlDbType.Int32).Value = Measurement.Input1;
		command.Parameters.Add("@input2", MySqlDbType.Int32).Value = Measurement.Input2;
		command.Parameters.Add("@input3", MySqlDbType.Int32).Value = Measurement.Input3;
		command.Parameters.Add("@input4", MySqlDbType.Int32).Value = Measurement.Input4;
		command.Parameters.Add("@input5", MySqlDbType.Int32).Value = Measurement.Input5;
		command.Parameters.Add("@input6", MySqlDbType.Int32).Value = Measurement.Input6;
		command.Parameters.Add("@input7", MySqlDbType.Int32).Value = Measurement.Input7;
		command.Parameters.Add("@input8", MySqlDbType.Int32).Value = Measurement.Input8;
		command.Parameters.Add("@input9", MySqlDbType.Int32).Value = Measurement.Input9;
		command.Parameters.Add("@input_10", MySqlDbType.Int32).Value = Measurement.Input10;
		command.Parameters.Add("@input_11", MySqlDbType.Int32).Value = Measurement.Input11;
		command.Parameters.Add("@input_12", MySqlDbType.Int32).Value = Measurement.Input12;
		command.Parameters.Add("@input_13", MySqlDbType.Int32).Value = Measurement.Input13;
		command.Parameters.Add("@input_14", MySqlDbType.Int32).Value = Measurement.Input14;
		command.Parameters.Add("@input_15", MySqlDbType.Int32).Value = Measurement.Input15;
		command.Parameters.Add("@odo1", MySqlDbType.Double).Value = Measurement.Odo1;
		command.Parameters.Add("@odo2", MySqlDbType.Double).Value = Measurement.Odo2;
		command.Parameters.Add("@odo3", MySqlDbType.Double).Value = Measurement.Odo3;
		command.Parameters.Add("@odo4", MySqlDbType.Double).Value = Measurement.Odo4;
		command.Parameters.Add("@odo5", MySqlDbType.Double).Value = Measurement.Odo5;
		command.Parameters.Add("@power_out_status", MySqlDbType.Int32).Value = General.PowerOutStatus;
		command.Parameters.Add("@power_voltage", MySqlDbType.Double).Value = General.PowerVol;
		command.Parameters.Add("@battery_voltage", MySqlDbType.Double).Value = General.BatteryVol;
		command.Parameters.Add("@battery_percent", MySqlDbType.Double).Value = General.BatteryPercent;
		command.Parameters.Add("@battery_level", MySqlDbType.Int32).Value = General.BatteryLevel;
		command.Parameters.Add("@battery_ischarged", MySqlDbType.Int32).Value = General.BatteryIsCharged;
		command.Parameters.Add("@memory_type", MySqlDbType.Int32).Value = General.MemoryType;
		command.Parameters.Add("@memory_status", MySqlDbType.Int32).Value = General.MemoryStatus;
		command.Parameters.Add("@device_temperature", MySqlDbType.Int32).Value = General.Temperature;
		command.Parameters.Add("@device_uptime", MySqlDbType.Double).Value = General.Uptime;
		command.Parameters.Add("@status_duration", MySqlDbType.Double).Value = LastData.StatusDuration;
		command.Parameters.Add("@status", MySqlDbType.Int32).Value = (int)General.Status;
		command.Parameters.Add("@today_distance", MySqlDbType.Double).Value = LastData.TodayDistance;
		command.Parameters.Add("@today_move_duration", MySqlDbType.Double).Value = LastData.TodayMoving;
		command.Parameters.Add("@today_driving_total", MySqlDbType.Double).Value = Driver.today_driving_time;
		command.Parameters.Add("@today_driving_current", MySqlDbType.Double).Value = Driver.current_driving_time;
		command.Parameters.Add("@today_driving_over4h", MySqlDbType.Int32).Value = Driver.today_drivingover4h_no;
		command.Parameters.Add("@last_time_driving", MySqlDbType.Int64).Value = Driver.lasttime_driving_utc;
		command.Parameters.Add("@week_driving_total", MySqlDbType.Double).Value = Driver.week_driving_time;
		command.Parameters.Add("@today_stop_count", MySqlDbType.Int32).Value = LastData.NumberOfStopTime;
		command.Parameters.Add("@today_number_speed_violations", MySqlDbType.Int32).Value = LastData.NumberOfSpeedViolations;
		command.Parameters.Add("@input", MySqlDbType.Int32).Value = General.Input;
		command.Parameters.Add("@mileage", MySqlDbType.Double).Value = GPS.Mileage;
		command.Parameters.Add("@pre_drivercode", MySqlDbType.String).Value = Driver.previous_driver_license;
		command.Parameters.Add("@geofence_id", MySqlDbType.Int32).Value = LastData.Geofence.Id;
		command.Parameters.Add("@history_speed", MySqlDbType.String).Value = Speed.HistorySpeed;
		command.Parameters.Add("@obd_info", MySqlDbType.JSON).Value = JsonConvert.SerializeObject(Utilities.Obd);
		command.Parameters.Add("@drivercode", MySqlDbType.String).Value = Driver.driver_license;
		command.Parameters.Add("@driver_name", MySqlDbType.String).Value = Driver.driver_name;
		DriverInfo driver_info = new DriverInfo(Driver.driver_license, Driver.driver_name);
		command.Parameters.Add("@driver_info", MySqlDbType.JSON).Value = (string.IsNullOrEmpty(driver_info.License) ? "{}" : JsonConvert.SerializeObject(Driver.driver_license));
		command.Parameters.Add("@today_engine_on", MySqlDbType.Double).Value = LastData.TodayEngineOn;
		command.Parameters.Add("@today_onstop_engine", MySqlDbType.Double).Value = LastData.TodayEngineOnStop;
		command.Parameters.Add("@start_status_ts", MySqlDbType.Int32).Value = LastData.StartStatusTS;
		command.Parameters.Add("@start_engine_on_stop_ts", MySqlDbType.Int32).Value = LastData.StartEngineOnStopTS;
		command.Parameters.Add("@history_transfering", MySqlDbType.Int32).Value = HistoryTransfering;
		return WPMySqlHelper.GetGeneratedQuery(command);
	}

	public dynamic ToLastDataObject(bool take_address = false)
	{
		DateTime origin = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
		dynamic obj = new ExpandoObject();
		obj.device_id = Id;
		obj.device_imei = IMEI;
		obj.user_id = User.Id;
		obj.username = User.UserName;
		obj.timestamp_utc = TimestampUTC;
		obj.updatetime_utc = UpdateTimeUTC;
		obj.trktime = DateTime.ToString("yyyy-MM-dd HH:mm:ss");
		obj.updatetime = origin.AddSeconds(UpdateTimeUTC).AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss");
		obj.latitude = GPS.Latitude;
		obj.longitude = GPS.Longitude;
		obj.altitude = GPS.Altitude;
		obj.satellites = General.Satellite;
		obj.speed = GPS.Speed;
		obj.direction = GPS.Heading;
		obj.address = GPS.Address;
		if (take_address)
		{
			obj.address = PostgisCommon.TakeAddress(GPS.Latitude, GPS.Longitude);
		}
		obj.gsm_signal = General.GSMSignal;
		obj.gsm_level = General.GsmLevel;
		obj.input1 = Measurement.Input1;
		obj.input2 = Measurement.Input2;
		obj.input3 = Measurement.Input3;
		obj.input4 = Measurement.Input4;
		obj.input5 = Measurement.Input5;
		obj.input6 = Measurement.Input6;
		obj.input7 = Measurement.Input7;
		obj.input8 = Measurement.Input8;
		obj.input9 = Measurement.Input9;
		obj.input_10 = Measurement.Input10;
		obj.input_11 = Measurement.Input11;
		obj.input_12 = Measurement.Input12;
		obj.input_13 = Measurement.Input13;
		obj.input_14 = Measurement.Input14;
		obj.input_15 = Measurement.Input15;
		obj.odo1 = Measurement.Odo1;
		obj.odo2 = Measurement.Odo2;
		obj.odo3 = Measurement.Odo3;
		obj.odo4 = Measurement.Odo4;
		obj.odo5 = Measurement.Odo5;
		obj.power_out_status = General.PowerOutStatus;
		obj.power_voltage = General.PowerVol;
		obj.battery_voltage = General.BatteryVol;
		obj.battery_percent = General.BatteryPercent;
		obj.battery_level = General.BatteryLevel;
		obj.battery_ischarged = General.BatteryIsCharged;
		obj.memory_type = General.MemoryType;
		obj.memory_status = General.MemoryStatus;
		obj.device_temperature = General.Temperature;
		obj.device_uptime = General.Uptime;
		obj.status_duration = LastData.StatusDuration;
		obj.status = (int)General.Status;
		obj.today_distance = LastData.TodayDistance;
		obj.today_move_duration = LastData.TodayMoving;
		obj.today_driving_total = Driver.today_driving_time;
		obj.today_driving_current = Driver.current_driving_time;
		obj.today_driving_over4h = Driver.today_drivingover4h_time;
		obj.last_time_driving = Driver.lasttime_driving_utc;
		obj.week_driving_total = Driver.week_driving_time;
		obj.today_stop_count = LastData.NumberOfStopTime;
		obj.today_number_speed_violations = LastData.NumberOfSpeedViolations;
		obj.lasttime_gps = GPS.LastTimeGPS;
		obj.geofenceObj = LastData.Geofence;
		obj.geofence_name = LastData.Geofence.Name;
		obj.inputObj = General.InputObj;
		obj.input = General.Input;
		obj.mileage = GPS.Mileage;
		obj.drivercode = Driver.driver_license;
		obj.pre_drivercode = Driver.previous_driver_license;
		obj.geofence_id = LastData.Geofence.Id;
		obj.history_speed = Speed.HistorySpeed;
		obj.obd_info = JsonConvert.SerializeObject(Utilities.Obd);
		obj.driver_license = Driver.driver_license;
		obj.driver_name = Driver.driver_name;
		DriverInfo driver_info = new DriverInfo(Driver.driver_license, Driver.driver_name);
		obj.driver_info = JsonConvert.SerializeObject(driver_info);
		obj.today_engine_on = LastData.TodayEngineOn;
		obj.today_onstop_engine = LastData.TodayEngineOnStop;
		obj.start_status_ts = LastData.StartStatusTS;
		obj.start_engine_on_stop_ts = LastData.StartEngineOnStopTS;
		return obj;
	}

	public double CalFuellevel()
	{
		if (Measurement.Input5 > 0)
		{
			return (double)Measurement.Input5 / 10.0;
		}
		if (Measurement.Input8 > 0)
		{
			return (double)Measurement.Input8 / 10.0;
		}
		if (Measurement.Input15 > 0)
		{
			return (double)Measurement.Input15 / 10.0;
		}
		return 0.0;
	}

	public dynamic ToTrackingObject()
	{
		DateTime origin = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
		dynamic obj = new ExpandoObject();
		obj.device_id = Id;
		obj.device_imei = IMEI;
		obj.number_plate = Name;
		obj.timestamp_utc = TimestampUTC;
		obj.trktime = DateTime.ToString("yyyy-MM-dd HH:mm:ss");
		obj.updatetime_utc = UpdateTimeUTC;
		obj.updatetime = origin.AddSeconds(UpdateTimeUTC).AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss");
		obj.latitude = GPS.Latitude;
		obj.longitude = GPS.Longitude;
		obj.speed = GPS.Speed;
		obj.icon = (string.IsNullOrEmpty(IconName) ? string.Empty : IconName.Split(".")[0]);
		obj.direction = GPS.Heading;
		obj.address = PostgisCommon.TakeAddress(GPS.Latitude, GPS.Longitude);
		obj.status = (int)General.Status;
		obj.status_duration = LastData.StatusDuration;
		obj.today_distance = LastData.TodayDistance;
		obj.fuel_level = CalFuellevel();
		return obj;
	}

	public dynamic ToDashboardDetailObject()
	{
		dynamic obj = new ExpandoObject();
		obj.device_id = Id;
		obj.device_imei = IMEI;
		obj.device_name = Name;
		obj.number_plate = NumberPlate;
		obj.timestamp_utc = TimestampUTC;
		obj.updatetime_utc = UpdateTimeUTC;
		obj.status = (int)General.Status;
		obj.active_date = (ActiveDate.HasValue ? ActiveDate.Value.ToString("yyyy-MM-dd HH:mm:ss") : string.Empty);
		obj.active_expire = (ActiveExpire.HasValue ? ActiveExpire.Value.ToString("yyyy-MM-dd HH:mm:ss") : string.Empty);
		obj.next_pay_time = (NextPayTime.HasValue ? NextPayTime.Value.ToString("yyyy-MM-dd HH:mm:ss") : string.Empty);
		obj.account = ((User != null) ? User.UserName : string.Empty);
		return obj;
	}

	public dynamic ToOwnershipInfoObject()
	{
		dynamic obj = new ExpandoObject();
		obj.id = Id;
		obj.device_imei = IMEI;
		obj.number_plate = (string.IsNullOrEmpty(NumberPlate) ? Name : NumberPlate);
		obj.account = ((User != null) ? User.UserName : string.Empty);
		obj.distributor = ((User != null) ? User.Agent : string.Empty);
		obj.sim_number = Simno;
		return obj;
	}

	public void CheckAndPushPackageToDataPool(DeviceInfo oldDeviceState, bool isHistoryPackage)
	{
		ValidMeasurement.UpdateValidFrom(Measurement);
		DeviceInfo clone = Clone();
		if (CheckNeedToSaveZdata(oldDeviceState))
		{
			clone.IsInsertZdata = true;
		}
		else
		{
			clone.IsInsertZdata = false;
		}
		if (CheckNeedToUpsertDriverInfo(oldDeviceState))
		{
			clone.IsUpsertDriverInfo = true;
		}
		else
		{
			clone.IsUpsertDriverInfo = false;
		}
		if (!isHistoryPackage)
		{
			DataPool.PushDataToQueue(clone);
		}
		else
		{
			DataPool.PushHistoryDataToQueue(clone);
		}
		PackageTypes.Clear();
	}

	public bool CheckNeedToSaveZdata(DeviceInfo old)
	{
		bool result = false;
		int threshold_second = 300;
		bool isTimeOverThreshold = (DateTime - LastSaveZdataDataTime).TotalSeconds >= (double)threshold_second;
		bool isNewDate = DateTime.Date != old.DateTime.Date;
		bool isChangeInput = General.Input != old.General.Input;
		bool isChangeStatus = General.Status != old.General.Status;
		bool isChangeMeasurementInput = Measurement.IsInputChange(old.Measurement);
		if (processor_model == "KAFKA" || processor_model == "AITHINGS" || processor_model == "SMBOX")
		{
			bool isChangeSpeed = GPS.Speed != old.GPS.Speed;
			if (GPS.Speed > 0.0 || isChangeSpeed || isTimeOverThreshold || isNewDate || isChangeInput || isChangeStatus || isChangeMeasurementInput)
			{
				result = true;
			}
			else
			{
				if (IsLog == 1)
				{
					Logger.PrintLog($"Device {"KAFKA"} - {IMEI} IGNORE push to POOL, current packagTypes {JsonConvert.SerializeObject(PackageTypes.Select((Constants.PackageType a) => a.ToString()))}", ConsoleColor.Yellow);
				}
				result = false;
			}
		}
		else if (PackageTypes.Contains(Constants.PackageType.GPS) || PackageTypes.Contains(Constants.PackageType.SIM) || PackageTypes.Contains(Constants.PackageType.OBD))
		{
			result = true;
		}
		else if (isTimeOverThreshold || isNewDate || isChangeInput || isChangeStatus || isChangeMeasurementInput)
		{
			result = true;
		}
		else
		{
			if (IsLog == 1)
			{
				Logger.PrintLog("Device " + IMEI + " IGNORE push to POOL, current packagTypes " + JsonConvert.SerializeObject(PackageTypes.Select((Constants.PackageType a) => a.ToString())), ConsoleColor.Yellow);
			}
			result = false;
		}
		if (result)
		{
			LastSaveZdataDataTime = DateTime;
		}
		return result;
	}

	public bool CheckNeedToUpsertDriverInfo(DeviceInfo old)
	{
		if (string.IsNullOrEmpty(Driver.driver_license))
		{
			return false;
		}
		if (Driver.driver_license == Driver.rfid_tag)
		{
			return false;
		}
		if (Driver.driver_license != old.Driver.driver_license || Driver.driver_name != old.Driver.driver_name)
		{
			return true;
		}
		return false;
	}

	public int GetMeasurementValue(string inputName)
	{
		return inputName switch
		{
			"input1" => Measurement.Input1, 
			"input2" => Measurement.Input2, 
			"input3" => Measurement.Input3, 
			"input4" => Measurement.Input4, 
			"input5" => Measurement.Input5, 
			"input6" => Measurement.Input6, 
			"input7" => Measurement.Input7, 
			"input8" => Measurement.Input8, 
			"input9" => Measurement.Input9, 
			"input10" => Measurement.Input10, 
			"input11" => Measurement.Input11, 
			"input12" => Measurement.Input12, 
			"input13" => Measurement.Input13, 
			"input14" => Measurement.Input14, 
			"input15" => Measurement.Input15, 
			_ => 0, 
		};
	}

	internal void UpdateDebugMode(int debug)
	{
		using MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		conn.Open();
		string query = "UPDATE tbl_devices SET is_debug = @is_debug WHERE id = @id;";
		using MySqlCommand cmd = new MySqlCommand(query, conn);
		cmd.Parameters.AddWithValue("@is_debug", debug);
		cmd.Parameters.AddWithValue("@id", Id);
		cmd.ExecuteNonQuery();
	}
}
