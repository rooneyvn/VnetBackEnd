using System;
using System.Collections.Generic;
using System.Linq;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Processors.VNETGPS;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.RabbitMQ;

public class RabbitProcessor
{
	public static int ProcessPackage(List<string> tcp_packages)
	{
		Dictionary<string, int> device_not_loggeds = new Dictionary<string, int>();
		for (int i = 0; i < tcp_packages.Count; i++)
		{
			string message = tcp_packages[i];
			try
			{
				string[] s = message.Split(",");
				string devType = s[0];
				string IMEI = s[1];
				if (DataPool.deviceImeiMaps.ContainsKey(IMEI))
				{
					long device_id = DataPool.deviceImeiMaps[IMEI];
					string dataAsHexString = s[2];
					byte[] currentpacket = MF.HexStringToByteArray(dataAsHexString);
					byte[] type = currentpacket.Skip(2).Take(2).Reverse()
						.ToArray();
					Constants.TCPPackageType dataType = (Constants.TCPPackageType)BitConverter.ToUInt16(type);
					if (Enum.IsDefined(typeof(Constants.TCPPackageType), dataType))
					{
						if (DataPool.listDevices.ContainsKey(device_id))
						{
							handle(device_id, IMEI, currentpacket, dataType);
						}
						else
						{
							device_not_loggeds[IMEI] = 0;
						}
						continue;
					}
					Logger.PrintError("Rabbit message `" + message + "` with dataType `" + dataType.ToString() + " not defined!");
				}
				else
				{
					device_not_loggeds[IMEI] = 0;
					DataPool.unknown_package_counter++;
				}
			}
			catch (Exception)
			{
				DataPool.IncrementLogInfo("RABBIT_PARSE_ERROR");
			}
		}
		return device_not_loggeds.Count;
	}

	private static void handle(long device_id, string device_imei, byte[] data, Constants.TCPPackageType packageType)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		string dateStr = Convert.ToHexString(data, 6, 6);
		DateTime package_timestamp = MF.ParseGpsDateTime(dateStr, gmt7Now);
		if (packageType == Constants.TCPPackageType.LOGIN)
		{
			return;
		}
		try
		{
			DeviceInfo device = DataPool.listDevices[device_id];
			DeviceInfo oldDeviceState = device.Clone();
			device.processor_model = "RABBIT_TCP";
			device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
			device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
			double timezoneMinute = 420.0;
			if (device.Config.IsTimeZoneConfig)
			{
				timezoneMinute = device.Config.TimeZoneMinute;
			}
			DateTime timestampUTC = package_timestamp.AddMinutes(0.0 - timezoneMinute);
			DateTime timestampGMT7 = timestampUTC.AddHours(7.0);
			if (timestampGMT7 < gmt7Now.AddYears(-5))
			{
				timestampGMT7 = new DateTime(gmt7Now.Year, gmt7Now.Month, gmt7Now.Day, timestampGMT7.Hour, timestampGMT7.Minute, timestampGMT7.Second);
				timestampUTC = timestampGMT7.AddHours(-7.0);
				device.need_firmware_update = 1;
			}
			if ((device.DateTime - timestampGMT7).TotalSeconds > (double)Constants.TIME_CHECK_PACKAGE_IS_HISTORY)
			{
				device.HistoryTransfering = 1;
				if (packageType == Constants.TCPPackageType.GPS_1 || packageType == Constants.TCPPackageType.GPS_2 || packageType == Constants.TCPPackageType.GPS_GENERAL || packageType == Constants.TCPPackageType.SPEED_1 || packageType == Constants.TCPPackageType.SPEED_2)
				{
					RabbitHistoryPool.Add(device_id, new RabbitHistoryItem
					{
						Data = data,
						PackageType = packageType,
						Timestamp = timestampGMT7
					});
				}
				return;
			}
			bool isHistoryPackage = false;
			if ((gmt7Now - timestampGMT7).TotalSeconds > (double)Constants.TIME_THRESHOLD_PACKAGE_IS_HISTORY)
			{
				device.HistoryTransfering = 1;
			}
			else
			{
				device.HistoryTransfering = 0;
			}
			if (device.IsLog == 1)
			{
				if (!string.IsNullOrEmpty(device_imei))
				{
					string logMessage = $"[{packageType}] packageTimestampGMT7={timestampGMT7.ToString("yyyy-MM-dd HH:mm:ss")}, strHex={BitConverter.ToString(data).Replace("-", "")}";
					Logger.WriteDevicePackage(device.processor_model, device_imei, logMessage);
				}
				Logger.PrintPackageInfo(packageType.ToString(), device_imei, "NEW", data.Length, package_timestamp);
			}
			lock (device)
			{
				ApplyAndDispatch(data, packageType, timestampUTC, device, oldDeviceState, isHistoryPackage);
			}
		}
		catch (Exception)
		{
			DataPool.IncrementLogInfo("RABBIT_PARSE_ERROR");
		}
	}

	public static void ProcessHistoryItem(RabbitHistoryItem item, DeviceInfo shadowDevice, DeviceInfo? liveDevice = null)
	{
		try
		{
			shadowDevice.processor_model = "RABBIT_TCP";
			DateTime timestampUTC = item.Timestamp.AddHours(-7.0);
			if (shadowDevice.IsLog == 1)
			{
				string logMessage = $"[{item.PackageType}] packageTimestampGMT7={item.Timestamp:yyyy-MM-dd HH:mm:ss}, strHex={BitConverter.ToString(item.Data).Replace("-", "")}";
				Logger.WriteDevicePackage(shadowDevice.processor_model, shadowDevice.IMEI, logMessage);
			}
			DeviceInfo oldState = shadowDevice.Clone();
			ApplyAndDispatch(item.Data, item.PackageType, timestampUTC, shadowDevice, oldState, isHistoryPackage: true);
			if (liveDevice != null)
			{
				MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintPackageParseError(item.PackageType.ToString(), shadowDevice.IMEI, "history error: " + ex.ToString());
			DataPool.IncrementLogInfo("RABBIT_PARSE_ERROR");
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

	private static void ApplyAndDispatch(byte[] data, Constants.TCPPackageType packageType, DateTime timestampUTC, DeviceInfo device, DeviceInfo oldDeviceState, bool isHistoryPackage)
	{
		if (!ValidPackage(timestampUTC, ref device))
		{
			DataPool.IncrementLogInfo("RABBIT_PARSE_ERROR");
			return;
		}
		switch (packageType)
		{
		case Constants.TCPPackageType.GPS_1:
		case Constants.TCPPackageType.GPS_2:
			device.ApplyTCPGPSPackage(data);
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
		case Constants.TCPPackageType.GENERAL_1:
		case Constants.TCPPackageType.GENERAL_2:
			device.ApplyTCPGeneralPackage(data);
			break;
		case Constants.TCPPackageType.GPS_GENERAL:
			device.ApplyTCPGPSGeneralPackage(data);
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
		case Constants.TCPPackageType.MEASURE_1:
		case Constants.TCPPackageType.MEASURE_2:
			device.ApplyTCPMeasurePackage(data);
			break;
		case Constants.TCPPackageType.IMAGE_1:
		case Constants.TCPPackageType.IMAGE_2:
			device.ApplyTCPImagePackage(data);
			break;
		case Constants.TCPPackageType.SPEED_1:
		case Constants.TCPPackageType.SPEED_2:
			device.ApplyTCPSpeedPackage(data);
			break;
		case Constants.TCPPackageType.DRIVER_1:
		case Constants.TCPPackageType.DRIVER_2:
			device.ApplyTCPDriverPackage(data);
			break;
		case Constants.TCPPackageType.USER_1:
		case Constants.TCPPackageType.USER_2:
			device.ApplyTCPUserPackage(data);
			break;
		case Constants.TCPPackageType.ALERT:
			device.ApplyTCPAlertPackage(data);
			break;
		case Constants.TCPPackageType.OBD:
			new OBDProcessor(data, ref device);
			break;
		}
		device.CalculateDrivingData(oldDeviceState);
		device.CheckResetSummary(oldDeviceState);
		device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage);
	}

	private static bool ValidPackage(DateTime timestampUTC, ref DeviceInfo device)
	{
		DateTime utcNow = DateTime.UtcNow;
		if (timestampUTC < Constants.MINIMUM_ALLOW_DATETIME || timestampUTC > Constants.MAXIMUM_ALLOW_DATETIME)
		{
			return false;
		}
		TimeSpan diffFromNow = timestampUTC.Subtract(utcNow);
		if (diffFromNow.TotalMinutes > 10.0 || diffFromNow.TotalDays < -180.0)
		{
			if (Program.log_level >= 3)
			{
				Logger.PrintError("Device `" + device.IMEI + "` time is too far from current time, package time at GMT+7 is " + timestampUTC.AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss"));
			}
			return false;
		}
		device.DateTime = timestampUTC.AddHours(7.0);
		device.Date = device.DateTime.ToString("ddMMyy");
		device.Date = MF.FixDateMonth00Error(device.Date);
		device.Time = device.DateTime.ToString("HHmmss");
		device.TimestampUTC = new DateTimeOffset(timestampUTC).ToUnixTimeSeconds();
		device.UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
		device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
		return true;
	}
}
