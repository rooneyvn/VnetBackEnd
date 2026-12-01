using System;
using System.Collections.Generic;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackMessageProcessor
{
	public const string MESSAGE_PREFIX = "PROTRACK";

	private const int MESSAGE_FIELD_COUNT = 3;

	private const int DEVICE_TIMEZONE_OFFSET_HOURS = 7;

	private const double MAX_FUTURE_DRIFT_MINUTES = 10.0;

	private const double MAX_PAST_DRIFT_DAYS = 180.0;

	public static int ProcessPackage(List<string> messages, string processor_type = "PROTRACK_TCP")
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		Dictionary<string, int> device_not_loggeds = new Dictionary<string, int>();
		for (int i = 0; i < messages.Count; i++)
		{
			string message = messages[i];
			try
			{
				string[] parts = message.Split(",");
				if (parts.Length < 3)
				{
					DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
					continue;
				}
				DeviceInfo device = ResolveDevice(parts[1]);
				if (device == null)
				{
					DataPool.unknown_package_counter++;
					device_not_loggeds[parts[1]] = 0;
				}
				else
				{
					ProcessOneMessage(message, parts, device, processor_type, gmt7Now);
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError("ProtrackMessageProcessor.ProcessPackage message `" + message + "` throw error: " + ex.Message);
				DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			}
		}
		return device_not_loggeds.Count;
	}

	private static DeviceInfo? ResolveDevice(string imei)
	{
		if (!DataPool.deviceImeiMaps.TryGetValue(imei, out var device_id))
		{
			return null;
		}
		if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo device))
		{
			return null;
		}
		return device;
	}

	private static void ProcessOneMessage(string message, string[] parts, DeviceInfo device, string processor_type, DateTime gmt7Now)
	{
		string strHex = parts[2];
		ProtrackFrame frame = TryParseFrame(strHex, device.IMEI);
		if (frame == null)
		{
			return;
		}
		DeviceInfo oldDeviceState = device.Clone();
		device.Protocol = parts[0];
		device.processor_model = processor_type;
		device.UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
		device.AlterStorageId(gmt7Now);
		if (device.IsLog == 1)
		{
			Logger.WriteDevicePackage(processor_type, device.IMEI, $"ProtrackMessageProcessor::ProcessPackage ProtocolNo={frame.protocol:X2}, strHex={strHex}");
		}
		device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
		if (IsLocationProtocol(frame.protocol) && TryQueueHistoryPackage(frame, device, message, processor_type, gmt7Now))
		{
			return;
		}
		lock (device)
		{
			ApplyAndDispatch(frame, device, oldDeviceState, isHistoryPackage: false);
		}
	}

	private static ProtrackFrame? TryParseFrame(string strHex, string imei)
	{
		byte[] raw;
		try
		{
			raw = Convert.FromHexString(strHex);
		}
		catch (FormatException)
		{
			Logger.PrintError("[Protrack] IMEI " + imei + " invalid hex payload: " + strHex);
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			return null;
		}
		string error;
		ProtrackFrame frame = ProtrackFrame.TryParse(raw, out error);
		if (frame == null || !frame.is_crc_valid)
		{
			Logger.PrintError($"[Protrack] IMEI {imei} invalid frame ({((frame == null) ? error : "CRC mismatch")}): {strHex}");
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			return null;
		}
		return frame;
	}

	private static bool IsLocationProtocol(byte protocol)
	{
		if (protocol != 49)
		{
			return protocol == 50;
		}
		return true;
	}

	private static bool TryQueueHistoryPackage(ProtrackFrame frame, DeviceInfo device, string message, string processor_type, DateTime gmt7Now)
	{
		DateTime? timestampGmt7 = GetPackageTimestampGmt7(frame);
		if (!timestampGmt7.HasValue)
		{
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			return true;
		}
		if ((device.DateTime - timestampGmt7.Value).TotalSeconds > (double)Constants.TIME_CHECK_PACKAGE_IS_HISTORY)
		{
			device.HistoryTransfering = 1;
			ProtrackHistoryPool.Add(device.Id, new ProtrackHistoryItem
			{
				Message = message,
				ProcessorType = processor_type,
				Timestamp = timestampGmt7.Value
			});
			return true;
		}
		device.HistoryTransfering = (((gmt7Now - timestampGmt7.Value).TotalSeconds > (double)Constants.TIME_THRESHOLD_PACKAGE_IS_HISTORY) ? 1 : 0);
		return false;
	}

	private static DateTime? GetPackageTimestampGmt7(ProtrackFrame frame)
	{
		DateTime? timeUtc = ProtrackBytes.ParseDateTimeUtc(frame.raw, frame.info_offset);
		if (timeUtc.HasValue)
		{
			return ProtrackDeviceApplier.ToDeviceLocalTime(timeUtc.Value);
		}
		return null;
	}

	private static void ApplyAndDispatch(ProtrackFrame frame, DeviceInfo device, DeviceInfo oldDeviceState, bool isHistoryPackage)
	{
		switch (frame.protocol)
		{
		case 19:
			ApplyParsed(ProtrackStatusParser.ParseHeartbeat(frame), device, delegate(ProtrackHeartbeatData d, DeviceInfo dev)
			{
				ProtrackDeviceApplier.ApplyHeartbeat(d, dev);
			});
			break;
		case 49:
			ApplyGpsPacket(frame, device, oldDeviceState);
			break;
		case 50:
			ApplyAlarmPacket(frame, device, oldDeviceState);
			break;
		case 80:
			ApplyParsed(ProtrackNetworkParser.ParseLbs(frame), device, delegate(ProtrackLbsData d, DeviceInfo dev)
			{
				ProtrackDeviceApplier.ApplyLbs(d, dev);
			});
			break;
		case 51:
			ApplyParsed(ProtrackNetworkParser.ParseWifi(frame), device, delegate(ProtrackWifiData d, DeviceInfo dev)
			{
				ProtrackDeviceApplier.ApplyWifi(d, dev);
			});
			break;
		case 148:
			ApplyParsed(ProtrackStatusParser.ParseInfoTransmission(frame), device, delegate(ProtrackInfoTransData d, DeviceInfo dev)
			{
				ProtrackDeviceApplier.ApplyInfoTransmission(d, dev);
			});
			break;
		case 33:
			LogCommandResponse(frame, device);
			break;
		default:
			Logger.PrintError($"[Protrack] IMEI {device.IMEI} unsupported protocol {frame.protocol:X2}, raw: {frame.raw_hex}");
			DataPool.unknown_package_counter++;
			break;
		case 1:
			break;
		}
		device.CalculateDrivingData(oldDeviceState);
		device.CheckResetSummary(oldDeviceState);
		device.CheckAndPushPackageToDataPool(oldDeviceState, isHistoryPackage);
	}

	private static void ApplyParsed<T>(T? parsed, DeviceInfo device, Action<T, DeviceInfo> apply) where T : class
	{
		if (parsed == null)
		{
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
		}
		else
		{
			apply(parsed, device);
		}
	}

	private static void ApplyGpsPacket(ProtrackFrame frame, DeviceInfo device, DeviceInfo oldDeviceState)
	{
		ProtrackGpsData data = ProtrackLocationParser.Parse(frame);
		if (data == null || !IsPackageTimeAcceptable(data.time_utc, device))
		{
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			return;
		}
		ProtrackDeviceApplier.ApplyGps(data, device);
		if (data.latitude == 0.0 || data.longitude == 0.0)
		{
			if (device.IsLog == 1)
			{
				Logger.PrintError("[Protrack] GPS package for device " + device.IMEI + " has lat or lon = 0");
			}
		}
		else
		{
			device.CalculateGPSData(oldDeviceState);
		}
	}

	private static void ApplyAlarmPacket(ProtrackFrame frame, DeviceInfo device, DeviceInfo oldDeviceState)
	{
		ProtrackAlarmData data = ProtrackAlarmParser.Parse(frame);
		if (data == null || !IsPackageTimeAcceptable(data.time_utc, device))
		{
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			return;
		}
		ProtrackDeviceApplier.ApplyAlarm(data, device);
		if (data.latitude != 0.0 && data.longitude != 0.0)
		{
			device.CalculateGPSData(oldDeviceState);
		}
	}

	private static bool IsPackageTimeAcceptable(DateTime timeUtc, DeviceInfo device)
	{
		if (timeUtc < Constants.MINIMUM_ALLOW_DATETIME || timeUtc > Constants.MAXIMUM_ALLOW_DATETIME)
		{
			if (device.IsLog == 1)
			{
				Logger.PrintError($"[Protrack] Device {device.IMEI} package time out of allowed range: {timeUtc:yyyy-MM-dd HH:mm:ss}");
			}
			device.Valid = false;
			return false;
		}
		TimeSpan diffFromNow = timeUtc.Subtract(DateTime.UtcNow);
		if (diffFromNow.TotalMinutes >= 10.0 || diffFromNow.TotalDays <= -180.0)
		{
			if (device.IsLog == 1)
			{
				Logger.PrintError($"[Protrack] Device {device.IMEI} package time too far from now: {timeUtc:yyyy-MM-dd HH:mm:ss} UTC");
			}
			device.Valid = false;
			return false;
		}
		return true;
	}

	private static void LogCommandResponse(ProtrackFrame frame, DeviceInfo device)
	{
		ProtrackCommandResponseData response = ProtrackNetworkParser.ParseCommandResponse(frame);
		if (response == null)
		{
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			return;
		}
		Logger.WriteDevicePackage(device.processor_model, device.IMEI, $"ProtrackMessageProcessor::CommandResponse flag={response.server_flag:X8}, content={response.content}");
	}

	public static void ProcessHistoryMessage(ProtrackHistoryItem item, DeviceInfo shadowDevice)
	{
		try
		{
			string[] parts = item.Message.Split(",");
			if (parts.Length < 3)
			{
				return;
			}
			ProtrackFrame frame = TryParseFrame(parts[2], shadowDevice.IMEI);
			if (frame != null)
			{
				shadowDevice.Protocol = parts[0];
				shadowDevice.processor_model = item.ProcessorType;
				DeviceInfo oldState = shadowDevice.Clone();
				ApplyAndDispatch(frame, shadowDevice, oldState, isHistoryPackage: true);
				if (DataPool.listDevices.TryGetValue(shadowDevice.Id, out DeviceInfo liveDevice))
				{
					MergeHistoryDailyTotalsToLiveDevice(liveDevice, oldState, shadowDevice);
				}
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("ProtrackMessageProcessor.ProcessHistoryMessage IMEI=" + shadowDevice.IMEI + " error: " + ex.Message);
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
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
