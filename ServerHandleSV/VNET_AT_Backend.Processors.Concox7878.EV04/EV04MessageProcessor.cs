using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.Concox7878.EV04;

public class EV04MessageProcessor
{
	public const string PACKAGE_CODE_LOGIN = "01";

	public const string PACKAGE_CODE_LOCATION = "22";

	public const string PACKAGE_CODE_LOCATION_EXTRA = "31";

	public const string PACKAGE_CODE_STATUS_INFO = "13";

	public const string PACKAGE_CODE_STRING_INFO = "21";

	public const string PACKAGE_CODE_ALARM = "26";

	public const string PACKAGE_CODE_MULTIPLE_BASE_EXTENSION = "2A";

	public const string PACKAGE_CODE_COMMAND_INFO = "80";

	public const string PACKAGE_CODE_USER = "94";

	public const string PACKAGE_SIM_ICCID_INFO = "0A";

	public const int SATELLITE_SLEEP_MODE = 99;

	public static int ProcessPackage(List<string> ev04_messages, string processor_type = "EV04")
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		Dictionary<string, int> device_not_loggeds = new Dictionary<string, int>();
		for (int i = 0; i < ev04_messages.Count; i++)
		{
			string message = ev04_messages[i];
			try
			{
				string[] s = message.Split(",");
				string devType = s[0];
				string IMEI = s[1];
				if (DataPool.deviceImeiMaps.ContainsKey(IMEI))
				{
					long device_id = DataPool.deviceImeiMaps[IMEI];
					if (DataPool.listDevices.ContainsKey(device_id))
					{
						DeviceInfo device = DataPool.listDevices[device_id];
						DeviceInfo oldDeviceState = device.Clone();
						device.Protocol = devType;
						device.processor_model = processor_type;
						device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
						device.AlterStorageId(gmt7Now);
						string strHex = s[2];
						string header = strHex.Substring(0, 4);
						string packageCode = strHex.Substring(6, 2);
						if (header != "7878" && Regex.IsMatch(strHex, "^7979"))
						{
							packageCode = strHex.Substring(8, 2);
						}
						if (device.IsLog == 1)
						{
							Logger.WriteDevicePackage(processor_type, device.IMEI, "EV04TCPProcessor::ProcessPacket ProtocolNo=" + packageCode + ", strHex=" + strHex);
						}
						device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
						switch (packageCode)
						{
						case "22":
						case "31":
						case "26":
						{
							DateTime? packageTimestampGMT7 = ParsePackageTimestamp(strHex, device);
							bool dropDueToFirmwareBug;
							if (!packageTimestampGMT7.HasValue)
							{
								DataPool.IncrementLogInfo("EV04_PARSE_ERROR");
							}
							else if (IsHistoryPackage(device, packageTimestampGMT7.Value, gmt7Now, out dropDueToFirmwareBug))
							{
								EV04HistoryPool.Add(device_id, new EV04HistoryItem
								{
									Message = message,
									ProcessorType = processor_type,
									Timestamp = packageTimestampGMT7.Value
								});
							}
							else if (!dropDueToFirmwareBug)
							{
								break;
							}
							goto end_IL_002d;
						}
						}
						lock (device)
						{
							ApplyAndDispatch(strHex, packageCode, device, oldDeviceState, isHistoryPackage: false);
						}
					}
					else
					{
						DataPool.unknown_package_counter++;
						device_not_loggeds[IMEI] = 0;
					}
				}
				else
				{
					DataPool.unknown_package_counter++;
					device_not_loggeds[IMEI] = 0;
				}
				end_IL_002d:;
			}
			catch (Exception ex)
			{
				Logger.PrintError("EV04Processor.ProcessPackage message `" + message + "` throw error: " + ex.Message);
			}
		}
		return device_not_loggeds.Count;
	}

	private static DateTime? ParsePackageTimestamp(string strHex, DeviceInfo device)
	{
		string packageDate = Convert.ToInt32(strHex.Substring(8, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(10, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(12, 2), 16).ToString().PadLeft(2, '0');
		string packageTime = Convert.ToInt32(strHex.Substring(14, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(16, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(18, 2), 16).ToString().PadLeft(2, '0');
		if (!DateTime.TryParseExact(packageDate + packageTime, "yyMMddHHmmss", null, DateTimeStyles.None, out var packageDt))
		{
			if (device.IsLog == 1)
			{
				Logger.PrintError("Device protocol EV04 `" + device.IMEI + " is invalid datetime format `yyMMddHHmmss`, package time is " + packageDate + packageTime);
			}
			return null;
		}
		double timezoneMinute = 0.0;
		if (device.Config.IsTimeZoneConfig)
		{
			timezoneMinute = device.Config.TimeZoneMinute;
		}
		return packageDt.AddMinutes(timezoneMinute * -1.0).AddHours(7.0);
	}

	private static bool IsHistoryPackage(DeviceInfo device, DateTime packageTimestampGMT7, DateTime gmt7Now, out bool dropDueToFirmwareBug)
	{
		dropDueToFirmwareBug = false;
		TimeSpan timeDiff = device.DateTime - packageTimestampGMT7;
		if (timeDiff.TotalSeconds > (double)Constants.TIME_CHECK_PACKAGE_IS_HISTORY)
		{
			if (timeDiff.TotalMinutes > 7.5 && timeDiff.TotalMinutes < 20.0)
			{
				dropDueToFirmwareBug = true;
				return false;
			}
			device.HistoryTransfering = 1;
			return true;
		}
		if ((gmt7Now - packageTimestampGMT7).TotalSeconds > (double)Constants.TIME_THRESHOLD_PACKAGE_IS_HISTORY)
		{
			device.HistoryTransfering = 1;
		}
		else
		{
			device.HistoryTransfering = 0;
		}
		return false;
	}

	private static void ApplyAndDispatch(string strHex, string packageCode, DeviceInfo device, DeviceInfo oldDeviceState, bool isHistoryPackage)
	{
		switch (packageCode)
		{
		case "13":
			ParseStatusPackage(strHex, ref device);
			break;
		case "94":
			ParseUserPackage(strHex, ref device);
			break;
		case "22":
			if (!ValidDeviceInfo(strHex, ref device))
			{
				DataPool.IncrementLogInfo("EV04_PARSE_ERROR");
				break;
			}
			ParseLocationPackage(strHex, ref device);
			if (device.GPS.Latitude == 0.0 || device.GPS.Longitude == 0.0)
			{
				if (device.IsLog == 1)
				{
					Logger.PrintError("GPS package for device " + device.IMEI + " error with lat or lon = 0");
				}
			}
			else
			{
				device.CalculateGPSData(oldDeviceState);
			}
			break;
		case "31":
			if (!ValidDeviceInfo(strHex, ref device))
			{
				DataPool.IncrementLogInfo("EV04_PARSE_ERROR");
				break;
			}
			ParseLocationExtraPackage(strHex, ref device);
			if (device.GPS.Latitude == 0.0 || device.GPS.Longitude == 0.0)
			{
				if (device.IsLog == 1)
				{
					Logger.PrintError("GPS package for device " + device.IMEI + " error with lat or lon = 0");
				}
			}
			else
			{
				device.CalculateGPSData(oldDeviceState);
			}
			break;
		}
		device.CalculateDrivingData(oldDeviceState);
		device.CheckResetSummary(oldDeviceState);
		device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage);
	}

	public static void ProcessHistoryMessage(EV04HistoryItem item, DeviceInfo shadowDevice)
	{
		try
		{
			string[] s = item.Message.Split(",");
			if (s.Length >= 3)
			{
				string devType = s[0];
				string strHex = s[2];
				shadowDevice.Protocol = devType;
				shadowDevice.processor_model = item.ProcessorType;
				string header = strHex.Substring(0, 4);
				string packageCode = strHex.Substring(6, 2);
				if (header != "7878" && Regex.IsMatch(strHex, "^7979"))
				{
					packageCode = strHex.Substring(8, 2);
				}
				DeviceInfo oldState = shadowDevice.Clone();
				ApplyAndDispatch(strHex, packageCode, shadowDevice, oldState, isHistoryPackage: true);
				if (DataPool.listDevices.TryGetValue(shadowDevice.Id, out DeviceInfo liveDevice))
				{
					MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
				}
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("EV04MessageProcessor.ProcessHistoryMessage IMEI=" + shadowDevice.IMEI + " error: " + ex.Message);
			DataPool.IncrementLogInfo("EV04_PARSE_ERROR");
		}
	}

	private static void MergeHistoryDailyTotalsToLiveDevice(DeviceInfo liveDevice, DeviceInfo oldShadowState, DeviceInfo newShadowState)
	{
		double deltaTodayDistance = newShadowState.LastData.TodayDistance - oldShadowState.LastData.TodayDistance;
		double deltaTodayMoving = newShadowState.LastData.TodayMoving - oldShadowState.LastData.TodayMoving;
		if (deltaTodayDistance <= 0.0 && deltaTodayMoving <= 0.0)
		{
			return;
		}
		lock (liveDevice)
		{
			if (!(newShadowState.DateTime.Date != liveDevice.DateTime.Date))
			{
				if (deltaTodayDistance > 0.0)
				{
					liveDevice.LastData.TodayDistance += deltaTodayDistance;
				}
				if (deltaTodayMoving > 0.0)
				{
					liveDevice.LastData.TodayMoving += deltaTodayMoving;
				}
			}
		}
	}

	public static void ParseUserPackage(string strHex, ref DeviceInfo device)
	{
		try
		{
			string dataCode = strHex.Substring(10, 2);
			device.PackageTypes.Add(Constants.PackageType.User);
			device.Utilities.U_ID = dataCode;
			if (dataCode == "0A")
			{
				string iccid = strHex.Substring(44, 20);
				device.PackageTypes.Add(Constants.PackageType.OBD);
				device.Utilities.Obd.VinNumber = iccid;
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("EV04Processor.ParseUserPackage IMEI `" + device.IMEI + "` message `" + strHex + "` throw error: " + ex.Message);
		}
	}

	public static void ParseStatusPackage(string strHex, ref DeviceInfo device)
	{
		try
		{
			int firstStatusByte = Convert.ToInt32(strHex.Substring(8, 2), 16);
			device.General.BatteryIsCharged = MF.CheckInput(firstStatusByte, 2) == 1;
			if (device.General.Satellite > 0)
			{
				device.NoGPS = MF.CheckInput(firstStatusByte, 6) == 0;
			}
			else
			{
				device.NoGPS = false;
			}
			device.General.BatteryLevel = Convert.ToInt32(strHex.Substring(10, 2), 16);
			device.General.BatteryPercent = ParseBatteryPercent(device.General.BatteryLevel);
			int gsm = Convert.ToInt32(strHex.Substring(12, 2), 16);
			device.General.GSMSignal = gsm;
			device.General.GsmLevel = MF.ParseGsmPercentConcox(gsm);
			int acc = ((MF.CheckInput(firstStatusByte, 1) != 0) ? 1 : 0);
			device.General.Input = acc;
			device.General.InputObj.ACC = acc;
			DateTime dateTimeUTC = DateTime.UtcNow;
			long timestamp = new DateTimeOffset(dateTimeUTC).ToUnixTimeSeconds();
			device.TimestampUTC = timestamp;
			device.DateTime = dateTimeUTC.AddHours(7.0);
			device.UpdateTimeUTC = timestamp;
			if (timestamp - device.LastTimeCalculateGPS > 300 && device.GPS.Speed > 0.0)
			{
				device.GPS.Speed = 0.0;
				if (device.NoGPS)
				{
					device.General.Status = Constants.DevStatus.LOST_GPS;
				}
				else
				{
					device.General.Status = Constants.DevStatus.STOPPED;
				}
			}
			if (!device.PackageTypes.Contains(Constants.PackageType.General))
			{
				device.PackageTypes.Add(Constants.PackageType.General);
			}
			device.Valid = true;
			device.need_to_update = true;
		}
		catch (Exception ex)
		{
			Logger.PrintError("EV04Processor.ParseStatusPackage IMEI `" + device.IMEI + "` message `" + strHex + "` throw error: " + ex.Message);
		}
	}

	public static void ParseAlarmPackage(string strHex, ref DeviceInfo deviceInfo)
	{
		try
		{
			int Satellite = Convert.ToInt32(strHex.Substring(21, 1), 16);
			double lat = getLatLongFromHex(strHex.Substring(22, 8));
			double lon = getLatLongFromHex(strHex.Substring(30, 8));
			if (lat != 0.0 && lon != 0.0)
			{
				deviceInfo.GPS.Latitude = lat;
				deviceInfo.GPS.Longitude = lon;
				deviceInfo.NoGPS = false;
			}
			else
			{
				deviceInfo.NoGPS = true;
			}
			deviceInfo.GPS.Speed = Convert.ToInt32(strHex.Substring(38, 2), 16);
			deviceInfo.GPS.Velocity = deviceInfo.GPS.Speed;
			string strStatus = Convert.ToString(Convert.ToInt32(strHex.Substring(40, 4), 16), 2).PadLeft(16, '0');
			deviceInfo.GPS.Heading = Convert.ToInt32(strStatus.Substring(6, 10), 2);
			int iInput = Convert.ToInt32(strStatus.Substring(0, 6), 2);
			deviceInfo.GPS.Latitude = ((MF.CheckInput(iInput, 0) == 1) ? deviceInfo.GPS.Latitude : (0.0 - deviceInfo.GPS.Latitude));
			deviceInfo.GPS.Longitude = ((MF.CheckInput(iInput, 1) == 0) ? deviceInfo.GPS.Longitude : (0.0 - deviceInfo.GPS.Longitude));
			int hasGPS = MF.CheckInput(iInput, 2);
			if (Satellite > 0)
			{
				deviceInfo.NoGPS = hasGPS != 1;
				deviceInfo.General.Satellite = Satellite;
			}
			else
			{
				deviceInfo.General.Satellite = 99;
				deviceInfo.NoGPS = false;
			}
			int firstStatusByte = Convert.ToInt32(strHex.Substring(62, 2), 16);
			string terminalInfo = Convert.ToString(Convert.ToInt32(strHex.Substring(62, 2), 16), 2).PadLeft(8, '0');
			deviceInfo.General.BatteryIsCharged = MF.CheckInput(firstStatusByte, 2) == 1;
			string termianlAlarm = terminalInfo.Substring(2, 3);
			Constants.EventType eventType = Constants.EventType.none;
			switch (termianlAlarm)
			{
			case "010":
				eventType = Constants.EventType.external_power_cut;
				break;
			}
			deviceInfo.General.BatteryLevel = Convert.ToInt32(strHex.Substring(64, 2), 16);
			deviceInfo.General.BatteryPercent = ParseBatteryPercent(deviceInfo.General.BatteryLevel);
			int gsm = Convert.ToInt32(strHex.Substring(66, 2), 16);
			deviceInfo.General.GSMSignal = gsm;
			deviceInfo.General.GsmLevel = MF.ParseGsmPercentConcox(gsm);
			deviceInfo.AlarmType = Convert.ToInt32(strHex.Substring(68, 2), 16);
			if (!deviceInfo.PackageTypes.Contains(Constants.PackageType.GPS))
			{
				deviceInfo.PackageTypes.Add(Constants.PackageType.GPS);
			}
			deviceInfo.need_to_update = true;
		}
		catch (Exception ex)
		{
			Logger.PrintError("EV04Processor.ParseAlarmPackage IMEI `" + deviceInfo.IMEI + "` message `" + strHex + "` throw error: " + ex.Message);
		}
	}

	public static void ParseLocationPackage(string strHex, ref DeviceInfo deviceInfo)
	{
		try
		{
			int packageLength = Convert.ToInt32(strHex.Substring(4, 2), 16);
			double lat = getLatLongFromHex(strHex.Substring(22, 8));
			double lon = getLatLongFromHex(strHex.Substring(30, 8));
			if (lat != 0.0 && lon != 0.0)
			{
				deviceInfo.GPS.Latitude = lat;
				deviceInfo.GPS.Longitude = lon;
				deviceInfo.NoGPS = false;
			}
			else
			{
				deviceInfo.NoGPS = true;
			}
			deviceInfo.GPS.Speed = Convert.ToInt32(strHex.Substring(38, 2), 16);
			string strStatus = Convert.ToString(Convert.ToInt32(strHex.Substring(40, 4), 16), 2).PadLeft(16, '0');
			deviceInfo.GPS.Heading = Convert.ToInt32(strStatus.Substring(6, 10), 2);
			int iInput = Convert.ToInt32(strStatus.Substring(0, 6), 2);
			deviceInfo.GPS.Latitude = ((MF.CheckInput(iInput, 0) == 1) ? deviceInfo.GPS.Latitude : (0.0 - deviceInfo.GPS.Latitude));
			deviceInfo.GPS.Longitude = ((MF.CheckInput(iInput, 1) == 0) ? deviceInfo.GPS.Longitude : (0.0 - deviceInfo.GPS.Longitude));
			deviceInfo.General.Input = ((Convert.ToInt32(strHex.Substring(60, 2), 16) == 1) ? 1 : 0);
			if (packageLength > 34)
			{
				deviceInfo.GPS.Mileage = Convert.ToInt32(strHex.Substring(66, 8), 16);
			}
			int Satellite = Convert.ToInt32(strHex.Substring(21, 1), 16);
			if (Satellite > 0)
			{
				deviceInfo.General.Satellite = Satellite;
				deviceInfo.NoGPS = MF.CheckInput(iInput, 2) == 0;
			}
			else
			{
				deviceInfo.General.Satellite = 99;
				deviceInfo.NoGPS = false;
			}
			if (deviceInfo.GPS.Speed > 0.0 && deviceInfo.General.Satellite > 0)
			{
				deviceInfo.General.Input = 1;
				deviceInfo.General.Status = Constants.DevStatus.RUNNING;
			}
			else if (deviceInfo.General.Satellite <= 0 || deviceInfo.NoGPS)
			{
				deviceInfo.General.Status = Constants.DevStatus.LOST_GPS;
			}
			else if (deviceInfo.GPS.Speed <= 0.0)
			{
				deviceInfo.General.Status = Constants.DevStatus.STOPPED;
			}
			deviceInfo.General.InputObj.ACC = deviceInfo.General.Input;
			if (!deviceInfo.PackageTypes.Contains(Constants.PackageType.GPS))
			{
				deviceInfo.PackageTypes.Add(Constants.PackageType.GPS);
			}
			deviceInfo.need_to_update = true;
		}
		catch (Exception ex)
		{
			Logger.PrintError("EV04Processor.ParseLocationPackage IMEI `" + deviceInfo.IMEI + "` message `" + strHex + "` throw error: " + ex.Message);
		}
	}

	public static void ParseLocationExtraPackage(string strHex, ref DeviceInfo deviceInfo)
	{
		try
		{
			int Satellite = Convert.ToInt32(strHex.Substring(21, 1), 16);
			double lat = getLatLongFromHex(strHex.Substring(22, 8));
			double lon = getLatLongFromHex(strHex.Substring(30, 8));
			if (lat != 0.0 && lon != 0.0)
			{
				deviceInfo.GPS.Latitude = lat;
				deviceInfo.GPS.Longitude = lon;
				deviceInfo.NoGPS = false;
			}
			else
			{
				deviceInfo.NoGPS = true;
			}
			deviceInfo.GPS.Speed = Convert.ToInt32(strHex.Substring(38, 2), 16);
			deviceInfo.GPS.Velocity = deviceInfo.GPS.Speed;
			string strStatus = Convert.ToString(Convert.ToInt32(strHex.Substring(40, 4), 16), 2).PadLeft(16, '0');
			deviceInfo.GPS.Heading = Convert.ToInt32(strStatus.Substring(6, 10), 2);
			int iInput = Convert.ToInt32(strStatus.Substring(0, 6), 2);
			deviceInfo.GPS.Latitude = ((MF.CheckInput(iInput, 0) == 1) ? deviceInfo.GPS.Latitude : (0.0 - deviceInfo.GPS.Latitude));
			deviceInfo.GPS.Longitude = ((MF.CheckInput(iInput, 1) == 0) ? deviceInfo.GPS.Longitude : (0.0 - deviceInfo.GPS.Longitude));
			deviceInfo.General.Input = ((Convert.ToInt32(strHex.Substring(60, 2), 16) == 1) ? 1 : 0);
			deviceInfo.GPS.Mileage = Convert.ToInt32(strHex.Substring(66, 8), 16);
			if (Satellite > 0)
			{
				deviceInfo.General.Satellite = Satellite;
				deviceInfo.NoGPS = MF.CheckInput(iInput, 2) == 0;
			}
			else
			{
				deviceInfo.General.Satellite = 99;
				deviceInfo.NoGPS = false;
			}
			if (deviceInfo.GPS.Speed > 0.0 && deviceInfo.General.Satellite > 0)
			{
				deviceInfo.General.Input = 1;
				deviceInfo.General.Status = Constants.DevStatus.RUNNING;
			}
			else if (deviceInfo.General.Satellite <= 0 || deviceInfo.NoGPS)
			{
				deviceInfo.General.Status = Constants.DevStatus.LOST_GPS;
			}
			else if (deviceInfo.GPS.Speed <= 0.0)
			{
				deviceInfo.General.Status = Constants.DevStatus.STOPPED;
			}
			deviceInfo.General.InputObj.ACC = deviceInfo.General.Input;
			if (!deviceInfo.PackageTypes.Contains(Constants.PackageType.GPS))
			{
				deviceInfo.PackageTypes.Add(Constants.PackageType.GPS);
			}
			deviceInfo.need_to_update = true;
		}
		catch (Exception ex)
		{
			Logger.PrintError("EV04Processor.ParseLocationExtraPackage IMEI `" + deviceInfo.IMEI + "` message `" + strHex + "` throw error: " + ex.Message);
		}
	}

	private static double getLatLongFromHex(string strHex)
	{
		double decVal = (double)Convert.ToInt32(strHex, 16) / 30000.0;
		if (decVal > 0.0)
		{
			long degree = (long)decVal / 60;
			double minutes = decVal - (double)(degree * 60);
			return (double)degree + minutes / 60.0;
		}
		return 0.0;
	}

	public static double ParseBatteryPercent(int batteryLevel)
	{
		double percent = 0.0;
		return batteryLevel switch
		{
			0 => 0.0, 
			1 => 17.0, 
			2 => 35.0, 
			3 => 52.0, 
			4 => 70.0, 
			5 => 87.0, 
			6 => 100.0, 
			_ => 0.0, 
		};
	}

	public static bool ValidDeviceInfo(string strHex, ref DeviceInfo device)
	{
		bool result = true;
		try
		{
			device.Date = Convert.ToInt32(strHex.Substring(8, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(10, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(12, 2), 16).ToString().PadLeft(2, '0');
			device.Time = Convert.ToInt32(strHex.Substring(14, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(16, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(18, 2), 16).ToString().PadLeft(2, '0');
			double timezoneMinute = 0.0;
			if (device.Config.IsTimeZoneConfig)
			{
				timezoneMinute = device.Config.TimeZoneMinute;
			}
			string strDateTime = device.Date + device.Time;
			if (DateTime.TryParseExact(strDateTime, "yyMMddHHmmss", null, DateTimeStyles.None, out var dateTime))
			{
				if (dateTime < Constants.MINIMUM_ALLOW_DATETIME || dateTime > Constants.MAXIMUM_ALLOW_DATETIME)
				{
					return false;
				}
				DateTime dateTimeUTC = dateTime.AddMinutes(timezoneMinute * -1.0);
				TimeSpan diffFromNow = dateTimeUTC.Subtract(DateTime.UtcNow);
				if (diffFromNow.TotalMinutes < 10.0 && diffFromNow.TotalDays > -180.0)
				{
					device.TimestampUTC = MF.ToTimestamp(dateTimeUTC);
					device.DateTime = dateTimeUTC.AddHours(7.0);
					device.UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
				}
				else
				{
					device.Valid = false;
					result = false;
					if (device.IsLog == 1)
					{
						Logger.PrintError("Device `" + device.IMEI + "` time is too far from current time, package time at GMT+7 is " + dateTimeUTC.AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss"));
					}
				}
			}
			else
			{
				device.Valid = false;
				result = false;
				if (device.IsLog == 1)
				{
					Logger.PrintError("Device `" + device.IMEI + "` time is invalid, package time is " + strDateTime + " with format `yyMMddHHmmss`");
				}
			}
		}
		catch (Exception ex)
		{
			device.Valid = false;
			result = false;
			if (device.IsLog == 1)
			{
				Logger.PrintError("Device `" + device.IMEI + "` throw error when parsing pakage strHex: " + strHex + " with err message: " + ex.Message);
			}
		}
		return result;
	}
}
