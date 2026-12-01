using System;
using System.Collections.Generic;
using System.Net.Sockets;
using VNET_AT_Backend.Handlers;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.Others;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TG102TCPProcessor
{
	public static Dictionary<string, DeviceClient> listTCPClient = new Dictionary<string, DeviceClient>();

	public Socket socket;

	public DeviceClient client;

	public byte[] DataBuff = new byte[1024];

	private int nextPos;

	private int packet_len;

	private byte[] currentpacket;

	private int dataType;

	private const int HEADER_LEN = 6;

	// 6 byte header ($$ + type + len) được giữ lại riêng, vì header cũng có thể bị TCP chia qua 2 lần nhận.
	private readonly byte[] header = new byte[HEADER_LEN];

	public TG102TCPProcessor(Socket s, DeviceClient c)
	{
		socket = s;
		client = c;
	}

	/// <summary>
	/// Ghép frame TG102 từ luồng byte TCP. Frame = 24 24 | type(2B BE) | L(2B LE) | ... | 23 23, tổng L + 18 byte.
	/// nextPos = số byte của frame hiện tại đã nhận (0..packet_len); trạng thái giữ qua các lần nhận,
	/// nên frame bị chia nhiều lần nhận hoặc nhiều frame dính liền trong 1 lần nhận đều được xử lý đúng.
	/// Trả 1 (ngắt kết nối) khi byte đầu frame không phải '$$'.
	/// </summary>
	public int gatherPacket(int nbByte, bool isDirect = true)
	{
		int i = 0;
		while (i < nbByte)
		{
			if (nextPos < HEADER_LEN)
			{
				byte b = DataBuff[i];
				if ((nextPos == 0 || nextPos == 1) && b != 36)
				{
					return 1;
				}
				header[nextPos] = b;
				nextPos++;
				i++;
				if (nextPos < HEADER_LEN)
				{
					continue;
				}
				dataType = (header[2] << 8) + header[3];
				packet_len = header[4] + (header[5] << 8) + 18;
				currentpacket = new byte[packet_len];
				Array.Copy(header, 0, currentpacket, 0, HEADER_LEN);
			}
			int byteCopy = Math.Min(packet_len - nextPos, nbByte - i);
			Array.Copy(DataBuff, i, currentpacket, nextPos, byteCopy);
			nextPos += byteCopy;
			i += byteCopy;
			if (nextPos != packet_len)
			{
				continue;
			}
			try
			{
				if (true)
				{
					DataPool.IncrementLogInfo("TCP");
					if (Enum.IsDefined(typeof(Constants.TCPPackageType), dataType))
					{
						Constants.TCPPackageType packageType = (Constants.TCPPackageType)dataType;
						if (packageType == Constants.TCPPackageType.LOGIN)
						{
							LoginModel package = new LoginModel(currentpacket);
							string dateStr = Convert.ToHexString(currentpacket, 6, 6);
							DateTime timestamp = MF.ParseGpsDateTime(dateStr, DateTime.UtcNow.AddHours(7.0));
							if (DataPool.deviceImeiMaps.ContainsKey(package.device_imei))
							{
								long device_id = DataPool.deviceImeiMaps[package.device_imei];
								if (DataPool.listDevices.ContainsKey(device_id))
								{
									client.reply(currentpacket);
									handle(client, currentpacket, Constants.TCPPackageType.LOGIN, isDirect);
								}
								else
								{
									DataPool.IncrementLogInfo("TCP_UNDEFINED");
								}
							}
							else
							{
								DataPool.IncrementLogInfo("TCP_UNDEFINED");
								DataPool.unknown_package_counter++;
							}
						}
						else
						{
							handle(client, currentpacket, packageType, isDirect);
						}
					}
					else
					{
						Logger.PrintError("Device `" + client.device_imei + "` received unknown package type: " + dataType.ToString("X4"));
					}
				}
			}
			catch (Exception ex)
			{
				Logger.exLog(client, ex.ToString());
				return 1;
			}
			nextPos = 0;
		}
		return 0;
	}

	private void handle(DeviceClient client, byte[] data, Constants.TCPPackageType packageType, bool isDirect)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		string dateStr = Convert.ToHexString(data, 6, 6);
		DateTime package_timestamp = MF.ParseGpsDateTime(dateStr, gmt7Now);
		string loginLogMessage = string.Empty;
		if (packageType == Constants.TCPPackageType.LOGIN)
		{
			LoginModel package = new LoginModel(data);
			Console.ForegroundColor = ConsoleColor.Green;
			loginLogMessage = $"[LoginHandler] Device `{package.device_imei}` login with firmware version `{package.firmware_version}` at {package_timestamp.ToString("yyyy-MM-dd HH:mm:ss")}";
			client.device_imei = package.device_imei;
			TcpConnectionStats.SetDeviceImei(client, client.device_imei);
			lock (listTCPClient)
			{
				listTCPClient[client.device_imei] = client;
			}
			if (HandleMQTT.subDeviceList.Contains(client.device_imei))
			{
				HandleMQTT.sendDeviceData(client.device_imei, BitConverter.ToString(data));
			}
			Console.ForegroundColor = ConsoleColor.Yellow;
			Console.ForegroundColor = ConsoleColor.White;
			return;
		}
		string device_imei = client.device_imei;
		try
		{
			long device_id = DataPool.deviceImeiMaps[device_imei];
			DeviceInfo device = DataPool.listDevices[device_id];
			DeviceInfo oldDeviceState = device.Clone();
			if (isDirect)
			{
				device.processor_model = "TG102_TCP";
			}
			else
			{
				device.processor_model = "TG102_TCP_COMMON";
			}
			device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
			device.AlterStorageId(gmt7Now);
			if (device.IsLog == 1 && packageType == Constants.TCPPackageType.LOGIN)
			{
				Logger.WriteDevicePackage(device.processor_model, device_imei, loginLogMessage);
			}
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
					TG102HistoryPool.Add(device_id, new TG102HistoryItem
					{
						Data = data,
						PackageType = packageType,
						ProcessorType = device.processor_model,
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
		catch (Exception ex)
		{
			Logger.PrintPackageParseError(packageType.ToString(), device_imei, " throw error message:" + ex.ToString());
			DataPool.IncrementLogInfo("TCP_PARSE_ERROR");
		}
	}

	public static void ProcessHistoryItem(TG102HistoryItem item, DeviceInfo shadowDevice, DeviceInfo? liveDevice = null)
	{
		try
		{
			shadowDevice.processor_model = item.ProcessorType;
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
			DataPool.IncrementLogInfo("TCP_PARSE_ERROR");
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
			DataPool.IncrementLogInfo("TCP_PARSE_ERROR");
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
