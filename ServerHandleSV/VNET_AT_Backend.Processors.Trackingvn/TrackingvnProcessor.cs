using System;
using Newtonsoft.Json;
using VNET_AT_Backend.Connectors;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.Trackingvn;

public class TrackingvnProcessor
{
	public static void ProcessPackage(TrackingvnPackage package)
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		string device_imei = package.TrackName;
		if (DataPool.deviceImeiMaps.ContainsKey(device_imei))
		{
			long device_id = DataPool.deviceImeiMaps[device_imei];
			if (DataPool.listDevices.ContainsKey(device_id))
			{
				try
				{
					DeviceInfo device = DataPool.listDevices[device_id];
					DeviceInfo oldDeviceState = device.Clone();
					device.processor_model = "TRACKINGVN";
					device.UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
					DateTime packageTime = package.TakeGmt7Datetime();
					if (!(packageTime == DateTime.MinValue) && !(device.DateTime.ToString("yyyy-MM-dd HH:mm:ss") == packageTime.ToString("yyyy-MM-dd HH:mm:ss")))
					{
						DataPool.IncrementLogInfo("OTHER");
						device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
						double timezoneMinute = 420.0;
						if (device.Config.IsTimeZoneConfig)
						{
							timezoneMinute = device.Config.TimeZoneMinute;
						}
						DateTime timestampGMT7 = packageTime.AddMinutes(0.0 - timezoneMinute).AddHours(7.0);
						bool isHistoryPackage = false;
						if (!((device.DateTime - timestampGMT7).TotalSeconds > (double)Constants.TIME_CHECK_PACKAGE_IS_HISTORY))
						{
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
								string json = JsonConvert.SerializeObject(package);
								if (!string.IsNullOrEmpty(device_imei))
								{
									Logger.WriteDevicePackage(device.processor_model, device_imei, json);
								}
							}
							lock (device)
							{
								ApplyAndDispatch(package, packageTime, device, oldDeviceState, isHistoryPackage);
								return;
							}
						}
						device.HistoryTransfering = 1;
						TrackingvnHistoryPool.Add(device_id, package);
					}
					return;
				}
				catch (Exception ex)
				{
					Logger.PrintPackageParseError("TRACKINGVN_ALL", device_imei, " throw error message:" + ex.ToString());
					DataPool.IncrementLogInfo("OTHER_PARSE_ERROR");
					return;
				}
			}
			DataPool.IncrementLogInfo("OTHER_UNDEFINED");
		}
		else
		{
			DataPool.IncrementLogInfo("OTHER_UNDEFINED");
		}
	}

	public static void ProcessHistoryPackage(TrackingvnPackage package, DeviceInfo shadowDevice, DeviceInfo? liveDevice = null)
	{
		string device_imei = package.TrackName;
		try
		{
			DateTime packageTime = package.TakeGmt7Datetime();
			if (packageTime == DateTime.MinValue)
			{
				return;
			}
			if (shadowDevice.IsLog == 1)
			{
				string json = JsonConvert.SerializeObject(package);
				if (!string.IsNullOrEmpty(device_imei))
				{
					Logger.WriteDevicePackage("TRACKINGVN", device_imei, json);
				}
			}
			DeviceInfo oldState = shadowDevice.Clone();
			ApplyAndDispatch(package, packageTime, shadowDevice, oldState, isHistoryPackage: true);
			if (liveDevice != null)
			{
				MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintPackageParseError("TRACKINGVN_ALL", device_imei, "history error: " + ex.ToString());
			DataPool.IncrementLogInfo("OTHER_PARSE_ERROR");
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

	private static void ApplyAndDispatch(TrackingvnPackage package, DateTime packageTime, DeviceInfo device, DeviceInfo oldDeviceState, bool isHistoryPackage)
	{
		if (!ValidPackage(packageTime, ref device))
		{
			DataPool.IncrementLogInfo("OTHER_PARSE_ERROR");
			return;
		}
		device.ApplyTrackingVNPackage(package);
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
		device.CalculateDrivingData(oldDeviceState);
		device.CheckResetSummary(oldDeviceState);
		device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage);
	}

	private static bool ValidPackage(DateTime package_timestamp, ref DeviceInfo device)
	{
		if (package_timestamp < Constants.MINIMUM_ALLOW_DATETIME || package_timestamp > Constants.MAXIMUM_ALLOW_DATETIME)
		{
			return false;
		}
		double timezoneMinute = 420.0;
		if (device.Config.IsTimeZoneConfig)
		{
			timezoneMinute = device.Config.TimeZoneMinute;
		}
		DateTime timestampUTC = package_timestamp.AddMinutes(0.0 - timezoneMinute);
		TimeSpan diffFromNow = timestampUTC.Subtract(DateTime.UtcNow);
		if (diffFromNow.TotalMinutes > 10.0 || diffFromNow.TotalDays < -180.0)
		{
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
