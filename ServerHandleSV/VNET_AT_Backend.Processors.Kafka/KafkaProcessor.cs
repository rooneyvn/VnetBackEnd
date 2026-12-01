using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaProcessor
{
	public static void ProcessPackage(string topic, List<string> messages, int? storage_id = null)
	{
		if (topic == null)
		{
			return;
		}
		switch (topic.Length)
		{
		case 7:
			switch (topic[4])
			{
			case 'g':
			{
				if (!(topic == "sub_gps"))
				{
					break;
				}
				List<KafkaGPSPackage> gps = new List<KafkaGPSPackage>();
				foreach (string message2 in messages)
				{
					try
					{
						KafkaGPSPackage package2 = JsonConvert.DeserializeObject<KafkaGPSPackage>(message2);
						if (package2 != null && package2.dateTime >= Constants.MINIMUM_ALLOW_DATETIME && package2.dateTime <= Constants.MAXIMUM_ALLOW_DATETIME)
						{
							gps.Add(package2);
						}
					}
					catch (Exception)
					{
						Logger.PrintError("Error when parse KafkaGPSPackage: " + message2);
					}
				}
				if (gps.Count > 0)
				{
					ProcessGPSPackage(gps, storage_id);
				}
				break;
			}
			case 'a':
			{
				if (!(topic == "sub_acc"))
				{
					break;
				}
				List<KafkaAccPackage> acc = new List<KafkaAccPackage>();
				foreach (string message in messages)
				{
					try
					{
						KafkaAccPackage package = JsonConvert.DeserializeObject<KafkaAccPackage>(message);
						if (package != null && package.dateTime >= Constants.MINIMUM_ALLOW_DATETIME && package.dateTime <= Constants.MAXIMUM_ALLOW_DATETIME)
						{
							acc.Add(package);
						}
					}
					catch (Exception)
					{
						Logger.PrintError("Error when parse KafkaAccPackage: " + message);
					}
				}
				if (acc.Count > 0)
				{
					ProcessAccPackage(acc, storage_id);
				}
				break;
			}
			}
			break;
		case 9:
			switch (topic[7])
			{
			case 'e':
			{
				if (!(topic == "sub_sleep"))
				{
					break;
				}
				List<KafkaSleepPackage> sleep = new List<KafkaSleepPackage>();
				foreach (string message4 in messages)
				{
					try
					{
						KafkaSleepPackage package4 = JsonConvert.DeserializeObject<KafkaSleepPackage>(message4);
						if (package4 != null && package4.dateTime >= Constants.MINIMUM_ALLOW_DATETIME && package4.dateTime <= Constants.MAXIMUM_ALLOW_DATETIME)
						{
							sleep.Add(package4);
						}
					}
					catch (Exception)
					{
						Logger.PrintError("Error when parse KafkaSleepPackage: " + message4);
					}
				}
				if (sleep.Count > 0)
				{
					ProcessSleepPackage(sleep, storage_id);
				}
				break;
			}
			case 'r':
				_ = topic == "sub_alarm";
				break;
			case 't':
			{
				if (!(topic == "sub_state"))
				{
					break;
				}
				List<KafkaStatePackage> state = new List<KafkaStatePackage>();
				foreach (string message5 in messages)
				{
					try
					{
						KafkaStatePackage package5 = JsonConvert.DeserializeObject<KafkaStatePackage>(message5);
						state.Add(package5);
					}
					catch (Exception)
					{
						Logger.PrintError("Error when parse KafkaStatePackage: " + message5);
					}
				}
				if (state.Count > 0)
				{
					ProcessStatePackage(state, storage_id);
				}
				break;
			}
			}
			break;
		case 8:
		{
			if (!(topic == "sub_card"))
			{
				break;
			}
			List<KafkaCardPackage> card = new List<KafkaCardPackage>();
			foreach (string message3 in messages)
			{
				try
				{
					KafkaCardPackage package3 = JsonConvert.DeserializeObject<KafkaCardPackage>(message3);
					if (package3 != null && package3.workTime >= Constants.MINIMUM_ALLOW_DATETIME && package3.workTime <= Constants.MAXIMUM_ALLOW_DATETIME)
					{
						card.Add(package3);
					}
				}
				catch (Exception)
				{
					Logger.PrintError("Error when parse KafkaCardPackage: " + message3);
				}
			}
			if (card.Count > 0)
			{
				ProcessCardPackage(card, storage_id);
			}
			break;
		}
		case 11:
		{
			if (!(topic == "sub_mileage"))
			{
				break;
			}
			List<KafkaMileagePackage> milage = new List<KafkaMileagePackage>();
			foreach (string message6 in messages)
			{
				try
				{
					KafkaMileagePackage package6 = JsonConvert.DeserializeObject<KafkaMileagePackage>(message6);
					if (package6 != null && package6.dateTime >= Constants.MINIMUM_ALLOW_DATETIME && package6.dateTime <= Constants.MAXIMUM_ALLOW_DATETIME)
					{
						milage.Add(package6);
					}
				}
				catch (Exception)
				{
					Logger.PrintError("Error when parse KafkaMileagePackage: " + message6);
				}
			}
			if (milage.Count > 0)
			{
				ProcessMileagePackage(milage, storage_id);
			}
			break;
		}
		case 18:
		{
			if (!(topic == "sub_driving_status"))
			{
				break;
			}
			List<KafkaDrivingStatusPackage> driving = new List<KafkaDrivingStatusPackage>();
			foreach (string message7 in messages)
			{
				try
				{
					KafkaDrivingStatusPackage package7 = JsonConvert.DeserializeObject<KafkaDrivingStatusPackage>(message7);
					if (package7 != null && package7.currentTime >= Constants.MINIMUM_ALLOW_DATETIME && package7.currentTime <= Constants.MAXIMUM_ALLOW_DATETIME)
					{
						driving.Add(package7);
					}
				}
				catch (Exception)
				{
					Logger.PrintError("Error when parse KafkaDrivingStatusPackage: " + message7);
				}
			}
			if (driving.Count > 0)
			{
				ProcessDrivingPackage(driving, storage_id);
			}
			break;
		}
		}
	}

	private static void ProcessGPSPackage(List<KafkaGPSPackage> packages, int? storage_id = null)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		Dictionary<string, int> device_not_loggeds = new Dictionary<string, int>();
		foreach (KafkaGPSPackage package in packages)
		{
			if (package.OriginalData == null || string.IsNullOrEmpty(package.deviceno))
			{
				continue;
			}
			if (DataPool.deviceImeiMaps.TryGetValue(package.deviceno, out var device_id) && DataPool.listDevices.ContainsKey(device_id))
			{
				DeviceInfo device = DataPool.listDevices[device_id];
				lock (device)
				{
					DeviceInfo oldDeviceState = device.Clone();
					if (device.IsLog == 1)
					{
						Logger.WriteDevicePackage("KAFKA", package.deviceno, "[sub_gps] " + JsonConvert.SerializeObject(package));
					}
					device.processor_model = "KAFKA";
					device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.LastKafkaPackageTime = gmt7Now;
					device.AlterStorageId(gmt7Now, storage_id);
					if (!device.IsSourceWinning("KAFKA"))
					{
						DataPool.IncrementLogInfo("KAFKA_SKIPPED_LOSING_SOURCE");
						continue;
					}
					device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
					DateTime? package_timestampGMT7 = ValidatePackage(ref device, package.dateTime, gmt7Now);
					if (!package_timestampGMT7.HasValue)
					{
						DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
						continue;
					}
					if (IsHistoryPackage(device, package_timestampGMT7.Value, gmt7Now))
					{
						KafkaHistoryPool.Add(device_id, new KafkaHistoryItem
						{
							Topic = "sub_gps",
							Payload = JsonConvert.SerializeObject(package),
							Timestamp = package_timestampGMT7.Value
						});
						continue;
					}
					bool isPositionCurrent = package_timestampGMT7.Value >= device.DateTime;
					if (package.IsSleepPackage())
					{
						if (!(package_timestampGMT7 < device.DateTime))
						{
							device.KafkaApplyPackageDateTime(package_timestampGMT7.Value);
							device.ApplyKafkaSleepPackage(package, oldDeviceState.Measurement);
							goto IL_0224;
						}
						continue;
					}
					if (isPositionCurrent)
					{
						device.KafkaApplyPackageDateTime(package_timestampGMT7.Value);
					}
					device.ApplyKafkaGPSPackage(package, oldDeviceState, isPositionCurrent);
					goto IL_0224;
					IL_0224:
					if (device.IsLog == 1)
					{
						Logger.PrintLog("Kafka device `" + device.IMEI + "` after apply package DateTime: " + device.DateTime.ToString("yyyy-MM-dd HH:mm:ss"));
					}
					device.CalculateGPSData(oldDeviceState);
					device.CalculateDrivingData(oldDeviceState);
					device.CheckResetSummary(oldDeviceState);
					device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage: false);
				}
			}
			else
			{
				DataPool.unknown_package_counter++;
				device_not_loggeds[package.deviceno] = 0;
			}
		}
		if (device_not_loggeds.Count > 0)
		{
			DataPool.IncrementLogInfo("KAFKA_UNDEFINED", device_not_loggeds.Count);
		}
	}

	private static void ProcessSleepPackage(List<KafkaSleepPackage> packages, int? storage_id = null)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		int device_not_logged_count = 0;
		foreach (KafkaSleepPackage package in packages)
		{
			if (package.OriginalData == null || string.IsNullOrEmpty(package.deviceno))
			{
				continue;
			}
			if (DataPool.deviceImeiMaps.TryGetValue(package.deviceno, out var device_id) && DataPool.listDevices.ContainsKey(device_id))
			{
				DeviceInfo device = DataPool.listDevices[device_id];
				lock (device)
				{
					DeviceInfo oldDeviceState = device.Clone();
					if (device.IsLog == 1)
					{
						Logger.WriteDevicePackage("KAFKA", package.deviceno, "[sub_sleep] " + JsonConvert.SerializeObject(package));
					}
					device.processor_model = "KAFKA";
					device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.LastKafkaPackageTime = gmt7Now;
					device.AlterStorageId(gmt7Now, storage_id);
					if (!device.IsSourceWinning("KAFKA"))
					{
						DataPool.IncrementLogInfo("KAFKA_SKIPPED_LOSING_SOURCE");
						continue;
					}
					device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
					DateTime? package_timestampGMT7 = ValidatePackage(ref device, package.dateTime, gmt7Now);
					if (!package_timestampGMT7.HasValue)
					{
						DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
					}
					else if (IsHistoryPackage(device, package_timestampGMT7.Value, gmt7Now))
					{
						KafkaHistoryPool.Add(device_id, new KafkaHistoryItem
						{
							Topic = "sub_sleep",
							Payload = JsonConvert.SerializeObject(package),
							Timestamp = package_timestampGMT7.Value
						});
					}
					else if (!string.IsNullOrEmpty(package.OriginalData.originalData) && !(package_timestampGMT7 < device.DateTime))
					{
						device.KafkaApplyPackageDateTime(package_timestampGMT7.Value);
						device.ApplyKafkaSleepPackage(package, oldDeviceState.Measurement);
						device.CalculateGPSData(oldDeviceState);
						device.CalculateDrivingData(oldDeviceState);
						device.CheckResetSummary(oldDeviceState);
						device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage: false);
					}
				}
			}
			else
			{
				device_not_logged_count++;
				DataPool.unknown_package_counter++;
			}
		}
		if (device_not_logged_count > 0)
		{
			DataPool.IncrementLogInfo("KAFKA_UNDEFINED", device_not_logged_count);
		}
	}

	private static void ProcessDrivingPackage(List<KafkaDrivingStatusPackage> packages, int? storage_id = null)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		int device_not_logged_count = 0;
		foreach (KafkaDrivingStatusPackage package in packages)
		{
			if (string.IsNullOrEmpty(package.vehicleNumber))
			{
				continue;
			}
			long device_id;
			bool status = DataPool.devicePlateMaps.TryGetValue(package.vehicleNumber, out device_id);
			if (!status)
			{
				status = DataPool.deviceImeiMaps.TryGetValue(package.vehicleNumber, out device_id);
			}
			if (status && DataPool.listDevices.ContainsKey(device_id))
			{
				DeviceInfo device = DataPool.listDevices[device_id];
				lock (device)
				{
					DeviceInfo oldDeviceState = device.Clone();
					if (device.IsLog == 1)
					{
						Logger.WriteDevicePackage("KAFKA", package.vehicleNumber, "[sub_driving_status] " + JsonConvert.SerializeObject(package));
					}
					device.processor_model = "KAFKA";
					device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.LastKafkaPackageTime = gmt7Now;
					device.AlterStorageId(gmt7Now, storage_id);
					if (!device.IsSourceWinning("KAFKA"))
					{
						DataPool.IncrementLogInfo("KAFKA_SKIPPED_LOSING_SOURCE");
						continue;
					}
					device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
					DateTime? package_timestampGMT7 = ValidatePackage(ref device, package.currentTime, gmt7Now);
					if (!package_timestampGMT7.HasValue)
					{
						DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
						continue;
					}
					if (IsHistoryPackage(device, package_timestampGMT7.Value, gmt7Now))
					{
						KafkaHistoryPool.Add(device_id, new KafkaHistoryItem
						{
							Topic = "sub_driving_status",
							Payload = JsonConvert.SerializeObject(package),
							Timestamp = package_timestampGMT7.Value
						});
						continue;
					}
					bool isPositionCurrent = package_timestampGMT7.Value >= device.DateTime;
					if (isPositionCurrent)
					{
						device.KafkaApplyPackageDateTime(package_timestampGMT7.Value);
					}
					device.ApplyKafkaDrivingPackage(package, isPositionCurrent);
					device.CalculateGPSData(oldDeviceState);
					device.CalculateDrivingData(oldDeviceState);
					device.CheckResetSummary(oldDeviceState);
					device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage: false);
				}
			}
			else
			{
				DataPool.unknown_package_counter++;
				device_not_logged_count++;
			}
		}
		if (device_not_logged_count > 0)
		{
			DataPool.IncrementLogInfo("KAFKA_UNDEFINED", device_not_logged_count);
		}
	}

	private static void ProcessCardPackage(List<KafkaCardPackage> packages, int? storage_id = null)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		int device_not_logged_count = 0;
		foreach (KafkaCardPackage package in packages)
		{
			if (string.IsNullOrEmpty(package.vehicleNumber))
			{
				continue;
			}
			long device_id;
			bool status = DataPool.devicePlateMaps.TryGetValue(package.vehicleNumber, out device_id);
			if (!status)
			{
				status = DataPool.deviceImeiMaps.TryGetValue(package.vehicleNumber, out device_id);
			}
			if (status && DataPool.listDevices.ContainsKey(device_id))
			{
				DeviceInfo device = DataPool.listDevices[device_id];
				lock (device)
				{
					DeviceInfo oldDeviceState = device.Clone();
					if (device.IsLog == 1)
					{
						Logger.WriteDevicePackage("KAFKA", package.vehicleNumber, "[sub_card] " + JsonConvert.SerializeObject(package));
					}
					device.processor_model = "KAFKA";
					device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.LastKafkaPackageTime = gmt7Now;
					device.AlterStorageId(gmt7Now, storage_id);
					if (!device.IsSourceWinning("KAFKA"))
					{
						DataPool.IncrementLogInfo("KAFKA_SKIPPED_LOSING_SOURCE");
						continue;
					}
					device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
					DateTime? package_timestampGMT7 = ValidatePackage(ref device, package.workTime, gmt7Now);
					if (!package_timestampGMT7.HasValue)
					{
						DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
						continue;
					}
					if (IsHistoryPackage(device, package_timestampGMT7.Value, gmt7Now))
					{
						KafkaHistoryPool.Add(device_id, new KafkaHistoryItem
						{
							Topic = "sub_card",
							Payload = JsonConvert.SerializeObject(package),
							Timestamp = package_timestampGMT7.Value
						});
						continue;
					}
					bool isPositionCurrent = package_timestampGMT7.Value >= device.DateTime;
					if (isPositionCurrent)
					{
						device.KafkaApplyPackageDateTime(package_timestampGMT7.Value);
					}
					device.ApplyKafkaCardPackage(package, isPositionCurrent);
					device.CalculateGPSData(oldDeviceState);
					device.CalculateDrivingData(oldDeviceState);
					device.CheckResetSummary(oldDeviceState);
					device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage: false);
				}
			}
			else
			{
				device_not_logged_count++;
				DataPool.unknown_package_counter++;
			}
		}
		if (device_not_logged_count > 0)
		{
			DataPool.IncrementLogInfo("KAFKA_UNDEFINED", device_not_logged_count);
		}
	}

	private static void ProcessAccPackage(List<KafkaAccPackage> packages, int? storage_id = null)
	{
	}

	private static void ProcessStatePackage(List<KafkaStatePackage> packages, int? storage_id = null)
	{
	}

	private static void ProcessMileagePackage(List<KafkaMileagePackage> packages, int? storage_id = null)
	{
	}

	private static DateTime? ValidatePackage(ref DeviceInfo device, DateTime package_timestamp, DateTime gmt7Now)
	{
		if (package_timestamp.ToString("yyyy-MM-dd HH:mm:ss") == "0001-01-01 00:00:00")
		{
			if (device.IsLog == 1)
			{
				Logger.PrintError("Device `" + device.IMEI + "` have invalid package DateTime, skip package");
			}
			return null;
		}
		if (device.IsLog == 1)
		{
			Logger.PrintLog("Kafka device handle `" + device.IMEI + "` package DateTime: " + package_timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
		}
		if (package_timestamp < Constants.MINIMUM_ALLOW_DATETIME || package_timestamp > Constants.MAXIMUM_ALLOW_DATETIME)
		{
			return null;
		}
		double timezoneMinute = 420.0;
		if (device.Config.IsTimeZoneConfig)
		{
			timezoneMinute = device.Config.TimeZoneMinute;
		}
		DateTime timestampUTC = package_timestamp.AddMinutes(0.0 - timezoneMinute);
		DateTime timestampGMT7 = timestampUTC.AddHours(7.0);
		TimeSpan diffFromNow = timestampGMT7 - gmt7Now;
		if (diffFromNow.TotalMinutes > 10.0 || diffFromNow.TotalDays < -180.0)
		{
			if (device.IsLog == 1)
			{
				Logger.PrintError("Device `" + device.IMEI + "` time is too far from current time, package time at GMT+7 is " + timestampUTC.AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss"));
			}
			return null;
		}
		return timestampGMT7;
	}

	private static bool IsHistoryPackage(DeviceInfo device, DateTime package_timestampGMT7, DateTime gmt7Now)
	{
		if ((device.DateTime - package_timestampGMT7).TotalSeconds > (double)Constants.TIME_CHECK_PACKAGE_IS_HISTORY)
		{
			device.HistoryTransfering = 1;
			return true;
		}
		if ((gmt7Now - package_timestampGMT7).TotalSeconds > (double)Constants.TIME_THRESHOLD_PACKAGE_IS_HISTORY)
		{
			device.HistoryTransfering = 1;
		}
		else
		{
			device.HistoryTransfering = 0;
		}
		return false;
	}

	public static void ProcessHistoryItem(KafkaHistoryItem item, DeviceInfo shadowDevice)
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		try
		{
			switch (item.Topic)
			{
			case "sub_gps":
			{
				KafkaGPSPackage gpsPackage = JsonConvert.DeserializeObject<KafkaGPSPackage>(item.Payload);
				if (gpsPackage != null)
				{
					ProcessHistoryGPS(gpsPackage, shadowDevice, gmt7Now);
				}
				break;
			}
			case "sub_sleep":
			{
				KafkaSleepPackage sleepPackage = JsonConvert.DeserializeObject<KafkaSleepPackage>(item.Payload);
				if (sleepPackage != null)
				{
					ProcessHistorySleep(sleepPackage, shadowDevice, gmt7Now);
				}
				break;
			}
			case "sub_driving_status":
			{
				KafkaDrivingStatusPackage drivingPackage = JsonConvert.DeserializeObject<KafkaDrivingStatusPackage>(item.Payload);
				if (drivingPackage != null)
				{
					ProcessHistoryDriving(drivingPackage, shadowDevice, gmt7Now);
				}
				break;
			}
			case "sub_card":
			{
				KafkaCardPackage cardPackage = JsonConvert.DeserializeObject<KafkaCardPackage>(item.Payload);
				if (cardPackage != null)
				{
					ProcessHistoryCard(cardPackage, shadowDevice, gmt7Now);
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError($"KafkaProcessor.ProcessHistoryItem [{item.Topic}] IMEI={shadowDevice.IMEI} error: " + ex.Message);
			DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
		}
	}

	private static void ProcessHistoryGPS(KafkaGPSPackage package, DeviceInfo shadowDevice, DateTime gmt7Now)
	{
		DeviceInfo oldState = shadowDevice.Clone();
		DateTime? pkgTimestamp = ValidatePackage(ref shadowDevice, package.dateTime, gmt7Now);
		if (!pkgTimestamp.HasValue)
		{
			DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
			return;
		}
		if (package.IsSleepPackage())
		{
			if (pkgTimestamp >= shadowDevice.DateTime)
			{
				shadowDevice.KafkaApplyPackageDateTime(pkgTimestamp.Value);
				shadowDevice.ApplyKafkaSleepPackage(package, oldState.Measurement);
			}
		}
		else
		{
			shadowDevice.KafkaApplyPackageDateTime(pkgTimestamp.Value);
			shadowDevice.ApplyKafkaGPSPackage(package, oldState);
		}
		shadowDevice.CalculateGPSData(oldState);
		shadowDevice.CalculateDrivingData(oldState);
		shadowDevice.CheckResetSummary(oldState);
		shadowDevice.CheckAndPushPackageToDataPool(oldState, isHistoryPackage: true);
		if (DataPool.listDevices.TryGetValue(shadowDevice.Id, out DeviceInfo liveDevice))
		{
			MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
		}
	}

	private static void ProcessHistorySleep(KafkaSleepPackage package, DeviceInfo shadowDevice, DateTime gmt7Now)
	{
		DeviceInfo oldState = shadowDevice.Clone();
		DateTime? pkgTimestamp = ValidatePackage(ref shadowDevice, package.dateTime, gmt7Now);
		if (!pkgTimestamp.HasValue)
		{
			DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
		}
		else if (!string.IsNullOrEmpty(package.OriginalData?.originalData))
		{
			shadowDevice.KafkaApplyPackageDateTime(pkgTimestamp.Value);
			shadowDevice.ApplyKafkaSleepPackage(package, oldState.Measurement);
			shadowDevice.CalculateGPSData(oldState);
			shadowDevice.CalculateDrivingData(oldState);
			shadowDevice.CheckResetSummary(oldState);
			shadowDevice.CheckAndPushPackageToDataPool(oldState, isHistoryPackage: true);
			if (DataPool.listDevices.TryGetValue(shadowDevice.Id, out DeviceInfo liveDevice))
			{
				MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
			}
		}
	}

	private static void ProcessHistoryDriving(KafkaDrivingStatusPackage package, DeviceInfo shadowDevice, DateTime gmt7Now)
	{
		DeviceInfo oldState = shadowDevice.Clone();
		DateTime? pkgTimestamp = ValidatePackage(ref shadowDevice, package.currentTime, gmt7Now);
		if (!pkgTimestamp.HasValue)
		{
			DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
			return;
		}
		shadowDevice.KafkaApplyPackageDateTime(pkgTimestamp.Value);
		shadowDevice.ApplyKafkaDrivingPackage(package);
		shadowDevice.CalculateGPSData(oldState);
		shadowDevice.CalculateDrivingData(oldState);
		shadowDevice.CheckResetSummary(oldState);
		shadowDevice.CheckAndPushPackageToDataPool(oldState, isHistoryPackage: true);
		if (DataPool.listDevices.TryGetValue(shadowDevice.Id, out DeviceInfo liveDevice))
		{
			MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
		}
	}

	private static void ProcessHistoryCard(KafkaCardPackage package, DeviceInfo shadowDevice, DateTime gmt7Now)
	{
		DeviceInfo oldState = shadowDevice.Clone();
		DateTime? pkgTimestamp = ValidatePackage(ref shadowDevice, package.workTime, gmt7Now);
		if (!pkgTimestamp.HasValue)
		{
			DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR");
			return;
		}
		shadowDevice.KafkaApplyPackageDateTime(pkgTimestamp.Value);
		shadowDevice.ApplyKafkaCardPackage(package);
		shadowDevice.CalculateGPSData(oldState);
		shadowDevice.CalculateDrivingData(oldState);
		shadowDevice.CheckResetSummary(oldState);
		shadowDevice.CheckAndPushPackageToDataPool(oldState, isHistoryPackage: true);
		if (DataPool.listDevices.TryGetValue(shadowDevice.Id, out DeviceInfo liveDevice))
		{
			MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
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
}
