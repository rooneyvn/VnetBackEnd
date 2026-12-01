using System;
using System.Globalization;
using Newtonsoft.Json;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.DeviceData;
using VNET_AT_Backend.Processors.Aithings;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.VNETGPS.Smbox;

public class SmboxProcessor
{
	public static void ProcessPackage(AithingsPackage package)
	{
		DataPool.IncrementLogInfo("SMBOX");
		string json = JsonConvert.SerializeObject(package);
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		DateTime timestamp = DateTime.ParseExact(package.timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
		string device_imei = package.imei;
		if (package.package_type == Constants.AithingsPackageType.DriverViolation)
		{
			ProcessDriverViolationEvent(package as AithingsDriverViolationPackage, device_imei, timestamp);
			return;
		}
		try
		{
			if (DataPool.deviceImeiMaps.ContainsKey(device_imei))
			{
				long device_id = DataPool.deviceImeiMaps[device_imei];
				if (DataPool.listDevices.ContainsKey(device_id))
				{
					DeviceInfo device = DataPool.listDevices[device_id];
					lock (device)
					{
						DeviceInfo oldDeviceState = device.Clone();
						device.LastSmboxPackageTime = gmt7Now;
						device.processor_model = "SMBOX";
						device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
						device.AlterStorageId(gmt7Now, package.storage_id);
						if (!device.IsSourceWinning("SMBOX"))
						{
							DataPool.IncrementLogInfo("SMBOX_SKIPPED_LOSING_SOURCE");
							return;
						}
						device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
						double timezoneMinute = 420.0;
						if (device.Config.IsTimeZoneConfig)
						{
							timezoneMinute = device.Config.TimeZoneMinute;
						}
						DateTime timestampGMT7 = timestamp.AddMinutes(0.0 - timezoneMinute).AddHours(7.0);
						if ((device.DateTime - timestampGMT7).TotalSeconds > (double)Constants.TIME_CHECK_PACKAGE_IS_HISTORY)
						{
							device.HistoryTransfering = 1;
							SmboxHistoryPool.Add(device_imei, package);
							if (device.IsLog == 1)
							{
								if (!string.IsNullOrEmpty(device_imei))
								{
									Logger.WriteDevicePackage("SMBOX", device_imei, "SMBOXProcessor::ProcessPacket packetType=" + package.package_type.ToString() + " content=" + json);
								}
								Logger.PrintPackageInfoWithProcessor("SMBOX", package.package_type.ToString(), device_imei, "OLD", json.Length, timestamp);
							}
							return;
						}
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
								Logger.WriteDevicePackage("SMBOX", device_imei, "SMBOXProcessor::ProcessPacket packetType=" + package.package_type.ToString() + " content=" + json);
							}
							Logger.PrintPackageInfoWithProcessor("SMBOX", package.package_type.ToString(), device_imei, "NEW", json.Length, timestamp);
						}
						ApplyAndDispatch(package, device, oldDeviceState, device_imei, isHistoryPackage: false);
						return;
					}
				}
				DataPool.IncrementLogInfo("SMBOX_UNDEFINED");
			}
			else
			{
				DataPool.IncrementLogInfo("SMBOX_UNDEFINED");
			}
		}
		catch (Exception)
		{
			DataPool.IncrementLogInfo("SMBOX_PARSE_ERROR");
		}
	}

	public static void ProcessHistoryPackage(AithingsPackage package, DeviceInfo shadowDevice, DeviceInfo? liveDevice = null)
	{
		string json = JsonConvert.SerializeObject(package);
		DateTime timestamp = DateTime.ParseExact(package.timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
		string device_imei = package.imei;
		if (package.package_type == Constants.AithingsPackageType.DriverViolation)
		{
			ProcessDriverViolationEvent(package as AithingsDriverViolationPackage, device_imei, timestamp);
			return;
		}
		try
		{
			if (shadowDevice.IsLog == 1)
			{
				if (!string.IsNullOrEmpty(device_imei))
				{
					Logger.WriteDevicePackage("SMBOX", device_imei, $"SMBOXProcessor::ProcessHistoryPacket packetType={package.package_type} content={json}");
				}
				Logger.PrintPackageInfoWithProcessor("SMBOX", package.package_type.ToString(), device_imei, "HIST", json.Length, timestamp);
			}
			DeviceInfo oldState = shadowDevice.Clone();
			ApplyAndDispatch(package, shadowDevice, oldState, device_imei, isHistoryPackage: true);
			if (liveDevice != null && package.package_type == Constants.AithingsPackageType.GPS)
			{
				MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintPackageParseError(package.package_type.ToString(), device_imei, "history error: " + ex.ToString());
			DataPool.IncrementLogInfo("SMBOX_PARSE_ERROR");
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

	private static void ProcessDriverViolationEvent(AithingsDriverViolationPackage? pkg, string device_imei, DateTime rawTimestamp)
	{
		if (pkg == null)
		{
			Logger.PrintPackageParseError("DriverViolation", device_imei, "package cast failed");
			DataPool.IncrementLogInfo("SMBOX_PARSE_ERROR");
			return;
		}
		try
		{
			if (rawTimestamp < Constants.MINIMUM_ALLOW_DATETIME || rawTimestamp > Constants.MAXIMUM_ALLOW_DATETIME)
			{
				Logger.PrintPackageParseError("DriverViolation", device_imei, "timestamp out of allowed range: " + rawTimestamp.ToString("yyyy-MM-dd HH:mm:ss"));
				DataPool.IncrementLogInfo("SMBOX_PARSE_ERROR");
				return;
			}
			double timezoneMinute = 420.0;
			if (DataPool.deviceImeiMaps.TryGetValue(device_imei, out var device_id) && DataPool.listDevices.TryGetValue(device_id, out DeviceInfo device) && device.Config.IsTimeZoneConfig)
			{
				timezoneMinute = device.Config.TimeZoneMinute;
			}
			DateTime timestampUTC = rawTimestamp.AddMinutes(0.0 - timezoneMinute);
			TimeSpan diffFromNow = timestampUTC.Subtract(DateTime.UtcNow);
			if (diffFromNow.TotalMinutes > 10.0 || diffFromNow.TotalDays < -180.0)
			{
				Logger.PrintPackageParseError("DriverViolation", device_imei, "timestamp too far from now (GMT+7): " + timestampUTC.AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss"));
				DataPool.IncrementLogInfo("SMBOX_PARSE_ERROR");
				return;
			}
			DateTime timestampGMT7 = timestampUTC.AddHours(7.0);
			if (!DataPool.deviceImeiMaps.TryGetValue(device_imei, out var resolvedDeviceId))
			{
				DataPool.IncrementLogInfo("SMBOX_UNDEFINED");
				return;
			}
			long timestampUTCSeconds = new DateTimeOffset(timestampUTC).ToUnixTimeSeconds();
			DriverViolation doc = new DriverViolation
			{
				id = Math.Abs(resolvedDeviceId) * 100000000000L + Math.Abs(timestampUTCSeconds % 100000000000L),
				timestamp = timestampGMT7,
				driver_license = pkg.driver_license,
				vehicle_plate = pkg.vehicle_plate,
				device_id = resolvedDeviceId,
				imei = device_imei,
				driver_name = pkg.driver_name,
				speed = pkg.speed,
				lat = pkg.lat,
				lon = pkg.lon,
				behavior = pkg.behavior
			};
			DataPool.pendingDriverViolations.Enqueue(doc);
			if (DataPool.listDevices.TryGetValue(resolvedDeviceId, out DeviceInfo logDevice) && logDevice.IsLog == 1)
			{
				Logger.WriteDevicePackage("SMBOX", device_imei, $"DriverViolation: behavior={pkg.behavior} speed={pkg.speed} lat={pkg.lat} lon={pkg.lon} driver={pkg.driver_license} at {timestampGMT7:yyyy-MM-dd HH:mm:ss}");
			}
		}
		catch (Exception ex)
		{
			Logger.PrintPackageParseError("DriverViolation", device_imei, "error: " + ex.ToString());
			DataPool.IncrementLogInfo("SMBOX_PARSE_ERROR");
		}
	}

	private static void ApplyAndDispatch(AithingsPackage package, DeviceInfo device, DeviceInfo oldDeviceState, string device_imei, bool isHistoryPackage)
	{
		if (!ValidPackage(package, device, out var isPositionCurrent))
		{
			DataPool.IncrementLogInfo("SMBOX_PARSE_ERROR");
			return;
		}
		switch (package.package_type)
		{
		case Constants.AithingsPackageType.GPS:
			if (package is AIthingsGPSPackage gps)
			{
				device.ApplyAithingsGPSPackage(gps, isPositionCurrent);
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
			}
			else
			{
				Logger.PrintPackageParseError(package.package_type.ToString(), device_imei, "GPS package is null");
			}
			break;
		case Constants.AithingsPackageType.General:
			if (package is AithingsGeneralPackage general)
			{
				device.ApplyAithingsGeneralPackage(general);
			}
			else
			{
				Logger.PrintPackageParseError(package.package_type.ToString(), device_imei, "General package is null");
			}
			break;
		case Constants.AithingsPackageType.Measurement:
			if (package is AithingsMeasurementPackage measurement)
			{
				device.ApplyAithingsMeasurePackage(measurement);
			}
			else
			{
				Logger.PrintPackageParseError(package.package_type.ToString(), device_imei, "Measurement package is null");
			}
			break;
		case Constants.AithingsPackageType.Driver:
			if (package is AithingsDriverPackage driver)
			{
				device.ApplyAithingsDriverPackage(driver);
			}
			else
			{
				Logger.PrintPackageParseError(package.package_type.ToString(), device_imei, "Driver package is null");
			}
			break;
		case Constants.AithingsPackageType.Speed:
			if (package is AithingsSpeedPackage speed)
			{
				device.ApplyAithingsSpeedPackage(speed);
			}
			else
			{
				Logger.PrintPackageParseError(package.package_type.ToString(), device_imei, "Speed package is null");
			}
			break;
		}
		device.CalculateDrivingData(oldDeviceState);
		device.CheckResetSummary(oldDeviceState);
		device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage);
	}

	private static bool ValidPackage(AithingsPackage package, DeviceInfo device, out bool isPositionCurrent)
	{
		isPositionCurrent = true;
		DateTime timestamp = DateTime.ParseExact(package.timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
		if (timestamp < Constants.MINIMUM_ALLOW_DATETIME || timestamp > Constants.MAXIMUM_ALLOW_DATETIME)
		{
			return false;
		}
		double timezoneMinute = 420.0;
		if (device.Config.IsTimeZoneConfig)
		{
			timezoneMinute = device.Config.TimeZoneMinute;
		}
		DateTime timestampUTC = timestamp.AddMinutes(0.0 - timezoneMinute);
		TimeSpan diffFromNow = timestampUTC.Subtract(DateTime.UtcNow);
		if (diffFromNow.TotalMinutes > 10.0 || diffFromNow.TotalDays < -180.0)
		{
			if (device.IsLog == 1)
			{
				Logger.PrintError("Device `" + device.IMEI + "` time is too far from current time, package time at GMT+7 is " + timestampUTC.AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss"));
			}
			return false;
		}
		DateTime timestampGMT7 = timestampUTC.AddHours(7.0);
		isPositionCurrent = timestampGMT7 >= device.DateTime;
		if (isPositionCurrent)
		{
			device.DateTime = timestampGMT7;
			device.Date = device.DateTime.ToString("ddMMyy");
			device.Date = MF.FixDateMonth00Error(device.Date);
			device.Time = device.DateTime.ToString("HHmmss");
			device.TimestampUTC = new DateTimeOffset(timestampUTC).ToUnixTimeSeconds();
			device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
		}
		device.UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
		return true;
	}
}
