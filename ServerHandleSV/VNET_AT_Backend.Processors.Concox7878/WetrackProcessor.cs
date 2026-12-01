using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.Concox7878;

public class WetrackProcessor
{
	public const string PACKAGE_CODE_LOGIN = "01";

	public const string PACKAGE_CODE_LOCATION = "12";

	public const string PACKAGE_CODE_STATUS_INFO = "13";

	public const string PACKAGE_CODE_STRING_INFO = "15";

	public const string PACKAGE_CODE_ALARM = "16";

	public const string PACKAGE_CODE_GPS_QUERY = "1A";

	public const string PACKAGE_CODE_COMMAND_INFO = "80";

	public static int ProcessPackage(List<string> wetrack_messages)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		Dictionary<string, int> device_not_loggeds = new Dictionary<string, int>();
		for (int i = 0; i < wetrack_messages.Count; i++)
		{
			string message = wetrack_messages[i];
			try
			{
				string[] s = message.Split(",");
				string devType = s[0];
				string IMEI = s[1];
				DeviceInfo device;
				DeviceInfo oldDeviceState;
				string strHex;
				string packageCode;
				if (DataPool.deviceImeiMaps.ContainsKey(IMEI))
				{
					long device_id = DataPool.deviceImeiMaps[IMEI];
					if (DataPool.listDevices.ContainsKey(device_id))
					{
						device = DataPool.listDevices[device_id];
						oldDeviceState = device.Clone();
						device.Protocol = devType;
						device.processor_model = "WETRACK";
						device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
						device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
						strHex = s[2];
						string header = strHex.Substring(0, 4);
						packageCode = strHex.Substring(6, 2);
						if (header != "7878" && Regex.IsMatch(strHex, "^7979"))
						{
							packageCode = strHex.Substring(8, 2);
						}
						if (device.IsLog == 1)
						{
							Logger.WriteDevicePackage(device.processor_model, device.IMEI, "WETRACKProcessor::ProcessPacket packageCode=" + packageCode + ", message=" + message);
						}
						if (!(packageCode == "12") && !(packageCode == "16"))
						{
							goto IL_0359;
						}
						string packageDate = Convert.ToInt32(strHex.Substring(8, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(10, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(12, 2), 16).ToString().PadLeft(2, '0');
						string packageTime = Convert.ToInt32(strHex.Substring(14, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(16, 2), 16).ToString().PadLeft(2, '0') + Convert.ToInt32(strHex.Substring(18, 2), 16).ToString().PadLeft(2, '0');
						if (!DateTime.TryParseExact(packageDate + packageTime, "yyMMddHHmmss", null, DateTimeStyles.None, out var packageDt))
						{
							if (device.IsLog == 1)
							{
								Logger.PrintError("Device protocol WeTrack `" + device.IMEI + " is invalid datetime format `yyMMddHHmmss`, package time is " + packageDate + packageTime);
							}
							DataPool.IncrementLogInfo("WETRACK_PARSE_ERROR");
							continue;
						}
						double timezoneMinute = 0.0;
						if (device.Config.IsTimeZoneConfig)
						{
							timezoneMinute = device.Config.TimeZoneMinute;
						}
						DateTime dateTimeGMT7 = packageDt.AddMinutes(timezoneMinute * -1.0).AddHours(7.0);
						if (!((device.DateTime - dateTimeGMT7).TotalSeconds > (double)Constants.TIME_CHECK_PACKAGE_IS_HISTORY))
						{
							if ((gmt7Now - dateTimeGMT7).TotalSeconds > (double)Constants.TIME_THRESHOLD_PACKAGE_IS_HISTORY)
							{
								device.HistoryTransfering = 1;
							}
							else
							{
								device.HistoryTransfering = 0;
							}
							goto IL_0359;
						}
						device.HistoryTransfering = 1;
						WetrackHistoryPool.Add(device_id, new WetrackHistoryItem
						{
							Message = message,
							Timestamp = dateTimeGMT7
						});
					}
					else
					{
						device_not_loggeds[IMEI] = 0;
					}
				}
				else
				{
					device_not_loggeds[IMEI] = 0;
				}
				goto end_IL_002d;
				IL_0359:
				lock (device)
				{
					ApplyAndDispatch(strHex, packageCode, device, oldDeviceState, isHistoryPackage: false);
				}
				end_IL_002d:;
			}
			catch (Exception ex)
			{
				Logger.PrintError("WetrackProcessor.ProcessPackage message `" + message + "` throw error: " + ex.Message);
			}
		}
		return device_not_loggeds.Count;
	}

	public static void ProcessHistoryMessage(WetrackHistoryItem item, DeviceInfo shadowDevice, DeviceInfo? liveDevice = null)
	{
		try
		{
			string[] s = item.Message.Split(",");
			if (s.Length >= 3)
			{
				string devType = s[0];
				string strHex = s[2];
				shadowDevice.Protocol = devType;
				shadowDevice.processor_model = "WETRACK";
				string header = strHex.Substring(0, 4);
				string packageCode = strHex.Substring(6, 2);
				if (header != "7878" && Regex.IsMatch(strHex, "^7979"))
				{
					packageCode = strHex.Substring(8, 2);
				}
				if (shadowDevice.IsLog == 1)
				{
					Logger.WriteDevicePackage(shadowDevice.processor_model, shadowDevice.IMEI, "WETRACKProcessor::ProcessHistoryMessage packageCode=" + packageCode + ", message=" + item.Message);
				}
				DeviceInfo oldState = shadowDevice.Clone();
				ApplyAndDispatch(strHex, packageCode, shadowDevice, oldState, isHistoryPackage: true);
				if (liveDevice != null)
				{
					MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
				}
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("WetrackProcessor.ProcessHistoryMessage IMEI=" + shadowDevice.IMEI + " error: " + ex.Message);
			DataPool.IncrementLogInfo("WETRACK_PARSE_ERROR");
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

	private static void ApplyAndDispatch(string strHex, string packageCode, DeviceInfo device, DeviceInfo oldDeviceState, bool isHistoryPackage)
	{
		switch (packageCode)
		{
		case "13":
			ParseStatusPackage(strHex, ref device);
			break;
		case "12":
			if (!ValidDeviceInfo(strHex, ref device))
			{
				DataPool.IncrementLogInfo("WETRACK_PARSE_ERROR");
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
		case "16":
			if (!ValidDeviceInfo(strHex, ref device))
			{
				DataPool.IncrementLogInfo("WETRACK_PARSE_ERROR");
			}
			else
			{
				ParseAlarmPackage(strHex, ref device);
			}
			break;
		}
		device.CalculateDrivingData(oldDeviceState);
		device.CheckResetSummary(oldDeviceState);
		device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage);
	}

	public static void ParseStatusPackage(string strHex, ref DeviceInfo device)
	{
		try
		{
			device.GPS.Speed = 0.0;
			int firstStatusByte = Convert.ToInt32(strHex.Substring(8, 2), 16);
			device.General.Input = 0;
			if (MF.CheckInput(firstStatusByte, 1) == 1)
			{
				device.General.Input = MF.SetBit(device.General.Input, status: true, 4);
			}
			else
			{
				device.General.Input = MF.SetBit(device.General.Input, status: false, 4);
			}
			device.General.BatteryIsCharged = MF.CheckInput(firstStatusByte, 2) == 1;
			device.General.BatteryLevel = Convert.ToInt32(strHex.Substring(10, 2), 16);
			device.General.BatteryPercent = ParseBatteryPercent(device.General.BatteryLevel);
			int gsm = Convert.ToInt32(strHex.Substring(12, 2), 16);
			device.General.GSMSignal = gsm;
			device.General.GsmLevel = MF.ParseGsmPercentConcox(gsm);
			if (!device.PackageTypes.Contains(Constants.PackageType.General))
			{
				device.PackageTypes.Add(Constants.PackageType.General);
			}
			if (!device.PackageTypes.Contains(Constants.PackageType.ZLog))
			{
				device.PackageTypes.Add(Constants.PackageType.ZLog);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("WetrackProcessor.ParseStatusPackage IMEI `" + device.IMEI + "` message `" + strHex + "` throw error: " + ex.Message);
		}
	}

	public static void ParseAlarmPackage(string strHex, ref DeviceInfo device)
	{
		try
		{
			device.General.Satellite = Convert.ToInt32(strHex.Substring(21, 1), 16);
			device.GPS.Latitude = (double)Convert.ToInt32(strHex.Substring(22, 8), 16) / 1800000.0;
			device.GPS.Longitude = (double)Convert.ToInt32(strHex.Substring(30, 8), 16) / 1800000.0;
			device.GPS.Velocity = Convert.ToInt32(strHex.Substring(38, 2), 16);
			device.GPS.Speed = Convert.ToInt32(strHex.Substring(38, 2), 16);
			string strStatus = Convert.ToString(Convert.ToInt32(strHex.Substring(40, 4), 16), 2).PadLeft(16, '0');
			device.GPS.Heading = Convert.ToInt32(strStatus.Substring(6, 10), 2);
			int iInput = Convert.ToInt32(strStatus.Substring(0, 6), 2);
			device.GPS.Latitude = ((MF.CheckInput(iInput, 0) == 1) ? device.GPS.Latitude : (0.0 - device.GPS.Latitude));
			device.GPS.Longitude = ((MF.CheckInput(iInput, 1) == 0) ? device.GPS.Longitude : (0.0 - device.GPS.Longitude));
			int hasGPS = MF.CheckInput(iInput, 2);
			device.NoGPS = hasGPS != 1;
			int firstStatusByte = Convert.ToInt32(strHex.Substring(62, 2), 16);
			string terminalInfo = Convert.ToString(Convert.ToInt32(strHex.Substring(62, 2), 16), 2).PadLeft(16, '0');
			device.General.Input = 0;
			if (MF.CheckInput(firstStatusByte, 1) == 1)
			{
				device.General.Input = MF.SetBit(device.General.Input, status: true, 4);
			}
			else
			{
				device.General.Input = MF.SetBit(device.General.Input, status: false, 4);
			}
			device.General.BatteryIsCharged = MF.CheckInput(firstStatusByte, 2) == 1;
			string termianlAlarm = terminalInfo.Substring(2, 3);
			Constants.EventType eventType = Constants.EventType.none;
			switch (termianlAlarm)
			{
			case "100":
				eventType = Constants.EventType.sos;
				break;
			case "011":
				eventType = Constants.EventType.battery_low;
				break;
			case "010":
				eventType = Constants.EventType.external_power_cut;
				break;
			case "001":
				eventType = Constants.EventType.shock;
				break;
			}
			device.General.BatteryLevel = Convert.ToInt32(strHex.Substring(64, 2), 16);
			device.General.BatteryPercent = ParseBatteryPercent(device.General.BatteryLevel);
			int gsm = Convert.ToInt32(strHex.Substring(66, 2), 16);
			device.General.GSMSignal = gsm;
			device.General.GsmLevel = MF.ParseGsmPercentConcox(gsm);
			switch (Convert.ToInt32(strHex.Substring(68, 2), 16))
			{
			case 1:
				eventType = Constants.EventType.sos;
				break;
			case 2:
				eventType = Constants.EventType.external_power_cut;
				break;
			case 3:
				eventType = Constants.EventType.shock;
				break;
			case 9:
				eventType = Constants.EventType.moving;
				break;
			}
			device.AlarmType = Convert.ToInt32(strHex.Substring(68, 2), 16);
			if (!device.PackageTypes.Contains(Constants.PackageType.GPS))
			{
				device.PackageTypes.Add(Constants.PackageType.GPS);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("WetrackProcessor.ParseAlarmPackage IMEI `" + device.IMEI + "` message `" + strHex + "` throw error: " + ex.Message);
		}
	}

	public static void ParseLocationPackage(string strHex, ref DeviceInfo deviceInfo)
	{
		try
		{
			deviceInfo.General.Satellite = Convert.ToInt32(strHex.Substring(21, 1), 16);
			deviceInfo.GPS.Latitude = (double)Convert.ToInt32(strHex.Substring(22, 8), 16) / 1800000.0;
			deviceInfo.GPS.Longitude = (double)Convert.ToInt32(strHex.Substring(30, 8), 16) / 1800000.0;
			deviceInfo.GPS.Velocity = Convert.ToInt32(strHex.Substring(38, 2), 16);
			deviceInfo.GPS.Speed = Convert.ToInt32(strHex.Substring(38, 2), 16);
			string strStatus = Convert.ToString(Convert.ToInt32(strHex.Substring(40, 4), 16), 2).PadLeft(16, '0');
			deviceInfo.GPS.Heading = Convert.ToInt32(strStatus.Substring(6, 10), 2);
			int iInput = Convert.ToInt32(strStatus.Substring(0, 6), 2);
			deviceInfo.GPS.Latitude = ((MF.CheckInput(iInput, 0) == 1) ? deviceInfo.GPS.Latitude : (0.0 - deviceInfo.GPS.Latitude));
			deviceInfo.GPS.Longitude = ((MF.CheckInput(iInput, 1) == 0) ? deviceInfo.GPS.Longitude : (0.0 - deviceInfo.GPS.Longitude));
			int hasGPS = MF.CheckInput(iInput, 2);
			deviceInfo.NoGPS = hasGPS != 1;
			int acc1 = MF.CheckInput(iInput, 5);
			int acc2 = MF.CheckInput(iInput, 6);
			deviceInfo.General.Input = 0;
			if (acc1 == 1 && acc2 == 1)
			{
				deviceInfo.General.Input = MF.SetBit(deviceInfo.General.Input, status: true, 4);
			}
			else
			{
				deviceInfo.General.Input = MF.SetBit(deviceInfo.General.Input, status: false, 4);
			}
			if (!deviceInfo.PackageTypes.Contains(Constants.PackageType.GPS))
			{
				deviceInfo.PackageTypes.Add(Constants.PackageType.GPS);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("WetrackProcessor.ParseLocationPackage IMEI `" + deviceInfo.IMEI + "` message `" + strHex + "` throw error: " + ex.Message);
		}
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
