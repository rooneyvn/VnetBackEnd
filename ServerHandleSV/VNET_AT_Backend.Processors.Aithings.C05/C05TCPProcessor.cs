using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using VNET_AT_Backend.Connectors;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.Others;

namespace VNET_AT_Backend.Processors.Aithings.C05;

public class C05TCPProcessor
{
	public const char PACKET_START = '[';

	public const char PACKET_END = ']';

	public const char FIELD_SEPARATOR = '*';

	public const char CONTENT_SEPARATOR = ',';

	public const string CMD_CR = "CR";

	public const string CMD_PING = "PING";

	public const string CMD_KA = "KA";

	public const string CMD_UD = "UD";

	public const string CMD_CRUD = "CRUD";

	public const string CMD_AL = "AL";

	public const string CMD_HEART = "heart";

	public const string CMD_TEMP = "temp";

	public const string CMD_BLOOD = "blood";

	public const string CMD_OXYGEN = "oxygen";

	public const string CMD_BLOODGLUCOSE = "bloodglucose";

	public const string CMD_ECG = "ecg";

	public static Dictionary<string, DeviceClient> listTCPClient = new Dictionary<string, DeviceClient>();

	public Socket socket;

	public DeviceClient client;

	public byte[] DataBuff = new byte[4096];

	private StringBuilder packetBuffer = new StringBuilder();

	private bool isCollecting;

	private static readonly string[] KNOWN_MANUFACTURERS = new string[4] { "MNYD", "IWGP", "IWAP", "TRVP" };

	public C05TCPProcessor(Socket s, DeviceClient c)
	{
		socket = s;
		client = c;
	}

	public int GatherPacket(int nbByte)
	{
		try
		{
			string receivedData = Encoding.ASCII.GetString(DataBuff, 0, nbByte);
			Logger.PrintLog($"[C05 TCP] Data received ({receivedData.Length} bytes): {receivedData}", ConsoleColor.Yellow);
			foreach (char c in receivedData)
			{
				switch (c)
				{
				case '[':
					isCollecting = true;
					packetBuffer.Clear();
					continue;
				case ']':
					if (isCollecting)
					{
						string packetContent = packetBuffer.ToString();
						isCollecting = false;
						packetBuffer.Clear();
						try
						{
							ProcessPacket(packetContent);
						}
						catch (Exception ex2)
						{
							Logger.exLog(client, $"[C05] Error processing packet: {ex2}");
						}
						continue;
					}
					break;
				}
				if (isCollecting)
				{
					packetBuffer.Append(c);
				}
			}
			return 0;
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05] GatherPacket error: {ex}");
			return 1;
		}
	}

	private void ProcessPacket(string packet)
	{
		packet = RemovePacketPrefix(packet);
		string[] fields = packet.Split('*');
		if (fields.Length < 4)
		{
			Logger.PrintError("[C05] Invalid packet format: " + packet);
			return;
		}
		string manufacturer = fields[0];
		string imei = fields[1];
		string contentLengthHex = fields[2];
		string content = string.Join('*'.ToString(), fields.Skip(3));
		if (!int.TryParse(contentLengthHex, NumberStyles.HexNumber, null, out var _))
		{
			Logger.PrintError("[C05] Invalid content length: " + contentLengthHex);
			return;
		}
		string[] contentParts = content.Split(',');
		if (contentParts.Length == 0)
		{
			return;
		}
		string command = contentParts[0].ToUpper();
		if (string.IsNullOrEmpty(client.device_imei))
		{
			client.device_imei = imei;
			lock (listTCPClient)
			{
				listTCPClient[imei] = client;
			}
		}
		Logger.WriteDevicePackage("C05_BRACELET", imei, $"Device {imei} received: [{packet}]");
		switch (command)
		{
		case "KA":
			HandleKeepAlive(manufacturer, imei, contentParts);
			return;
		case "CRUD":
		case "UD":
			HandleLocationData(manufacturer, imei, contentParts, content);
			return;
		case "AL":
			HandleAlarm(manufacturer, imei, contentParts, content);
			return;
		case "HEART":
			HandleHeartRate(manufacturer, imei, contentParts);
			return;
		case "BLOOD":
			HandleBloodPressure(manufacturer, imei, contentParts);
			return;
		case "OXYGEN":
			HandleBloodOxygen(manufacturer, imei, contentParts);
			return;
		case "BLOODGLUCOSE":
			HandleBloodGlucose(manufacturer, imei, contentParts);
			return;
		case "ECG":
			HandleECG(manufacturer, imei, contentParts, content);
			return;
		}
		Logger.PrintLog($"[C05 Unknown] Device {imei} command: {command}, content: {content}", ConsoleColor.Gray);
	}

	private void HandlePing(string manufacturer, string imei, string[] contentParts)
	{
		DateTime utcNow = DateTime.UtcNow;
		DateTime gmt7Now = utcNow.AddHours(7.0);
		try
		{
			int bindStatus = 0;
			if (DataPool.deviceImeiMaps.ContainsKey(imei))
			{
				long device_id = DataPool.deviceImeiMaps[imei];
				if (DataPool.listDevices.ContainsKey(device_id))
				{
					DeviceInfo device = DataPool.listDevices[device_id];
					device.processor_model = "C05_BRACELET";
					device.UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
					device.DateTime = gmt7Now;
					device.Date = device.DateTime.ToString("ddMMyy");
					device.Time = device.DateTime.ToString("HHmmss");
					device.TimestampUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
					device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
					device.need_to_update = true;
					bindStatus = 1;
				}
			}
			Console.ForegroundColor = ConsoleColor.Green;
			Console.Write($"[C05 PING][{imei}] IP {client.remoteIp} at {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
			Console.ForegroundColor = ConsoleColor.Yellow;
			Console.WriteLine(" | Status: " + ((bindStatus == 1) ? "Bound" : "Unbound"));
			Console.ForegroundColor = ConsoleColor.White;
			string responseContent = $"{"PING"},{bindStatus}";
			SendResponse(manufacturer, imei, responseContent);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 PING Error] {ex}");
		}
	}

	private void HandleKeepAlive(string manufacturer, string deviceId, string[] contentParts)
	{
		try
		{
			string date = ((contentParts.Length > 1) ? contentParts[1] : "");
			string steps = ((contentParts.Length > 2) ? contentParts[2] : "0");
			string rolls = ((contentParts.Length > 3) ? contentParts[3] : "0");
			string battery = ((contentParts.Length > 4) ? contentParts[4] : "0");
			string mileage = ((contentParts.Length > 5) ? contentParts[5] : "0");
			Logger.PrintLog($"[C05 Received][KA] Device {deviceId} - Date: {date}, Steps: {steps}, Battery: {battery}%, Mileage: {mileage}", ConsoleColor.Cyan);
			if (DataPool.deviceImeiMaps.TryGetValue(deviceId, out var device_id) && DataPool.listDevices.TryGetValue(device_id, out DeviceInfo device))
			{
				DateTime utcNow = DateTime.UtcNow;
				DateTime gmt7Now = utcNow.AddHours(7.0);
				lock (device)
				{
					DeviceInfo oldDeviceState = device.Clone();
					device.processor_model = "C05_BRACELET";
					device.DateTime = gmt7Now;
					device.Date = device.DateTime.ToString("ddMMyy");
					device.Time = device.DateTime.ToString("HHmmss");
					device.TimestampUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
					device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
					if (int.TryParse(battery, out var batteryPercent))
					{
						device.General.BatteryPercent = batteryPercent;
						device.General.BatteryLevel = batteryPercent / 20;
					}
					if (double.TryParse(mileage, out var mileageValue))
					{
						device.GPS.Mileage = mileageValue;
					}
					DeviceInfo clone = device.Clone();
					clone.IsInsertZdata = true;
					DataPool.PushDataToQueue(clone);
					device.need_to_update = true;
				}
			}
			SendResponse(manufacturer, deviceId, "KA");
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 KA Error] {ex}");
		}
	}

	private void HandleLocationData(string manufacturer, string imei, string[] contentParts, string rawContent)
	{
		try
		{
			if (contentParts.Length < 10)
			{
				Logger.PrintError("[C05 UD] Invalid location data format for device " + imei);
				return;
			}
			string date = ((contentParts.Length > 1) ? contentParts[1] : "");
			string time = ((contentParts.Length > 2) ? contentParts[2] : "");
			string valid = ((contentParts.Length > 3) ? contentParts[3] : "V");
			string lat = ((contentParts.Length > 4) ? contentParts[4] : "0");
			string latDir = ((contentParts.Length > 5) ? contentParts[5] : "N");
			string lon = ((contentParts.Length > 6) ? contentParts[6] : "0");
			string lonDir = ((contentParts.Length > 7) ? contentParts[7] : "E");
			string speedStr = ((contentParts.Length > 8) ? contentParts[8] : "0");
			string directionStr = ((contentParts.Length > 9) ? contentParts[9] : "0");
			string altitudeStr = ((contentParts.Length > 10) ? contentParts[10] : "0");
			string satellitesStr = ((contentParts.Length > 11) ? contentParts[11] : "0");
			string signalStr = ((contentParts.Length > 12) ? contentParts[12] : "0");
			string batteryStr = ((contentParts.Length > 13) ? contentParts[13] : "0");
			string steps = ((contentParts.Length > 14) ? contentParts[14] : "0");
			string rolls = ((contentParts.Length > 15) ? contentParts[15] : "0");
			string status = ((contentParts.Length > 16) ? contentParts[16] : "00000000");
			uint statusValue = 0u;
			uint.TryParse(status, NumberStyles.HexNumber, null, out statusValue);
			bool lowBattery = (statusValue & 1) != 0;
			bool inactive = (statusValue & 0x10) != 0;
			bool sosAlert = (statusValue & 0x10000) != 0;
			bool lowBatteryAlert = (statusValue & 0x20000) != 0;
			double latitude = ParseCoordinate(lat, latDir);
			double longitude = ParseCoordinate(lon, lonDir);
			double.TryParse(speedStr, out var speed);
			int.TryParse(directionStr, out var direction);
			double.TryParse(altitudeStr, out var altitude);
			int.TryParse(satellitesStr, out var satellites);
			int.TryParse(signalStr, out var signal);
			int.TryParse(batteryStr, out var battery);
			LBS lbsData = null;
			List<WiFiAP> wifiList = new List<WiFiAP>();
			if (valid == "V" && latitude == 0.0 && longitude == 0.0 && contentParts.Length > 17)
			{
				int currentIndex = 17;
				if (contentParts.Length > currentIndex && int.TryParse(contentParts[currentIndex], out var numBaseStations))
				{
					currentIndex++;
					if (numBaseStations > 0 && contentParts.Length > currentIndex + 5)
					{
						int.TryParse(contentParts[currentIndex], out var gsmDelay);
						currentIndex++;
						int.TryParse(contentParts[currentIndex], out var mcc);
						currentIndex++;
						int.TryParse(contentParts[currentIndex], out var mnc);
						currentIndex++;
						int.TryParse(contentParts[currentIndex], out var lac);
						currentIndex++;
						int.TryParse(contentParts[currentIndex], out var cellId);
						currentIndex++;
						int.TryParse(contentParts[currentIndex], out var lbsSignal);
						currentIndex++;
						lbsData = new LBS
						{
							net_mcc = mcc,
							net_mnc = mnc,
							net_lac = lac,
							net_cellid = cellId,
							reserved = gsmDelay,
							signal = lbsSignal
						};
						Logger.PrintLog($"[C05 LBS] Device {imei} - {lbsData}", ConsoleColor.Yellow);
					}
					if (contentParts.Length > currentIndex && int.TryParse(contentParts[currentIndex], out var numWifi))
					{
						currentIndex++;
						for (int i = 0; i < numWifi; i++)
						{
							if (currentIndex + 2 >= contentParts.Length)
							{
								break;
							}
							string wifiName = contentParts[currentIndex];
							currentIndex++;
							string wifiMac = contentParts[currentIndex];
							currentIndex++;
							int.TryParse(contentParts[currentIndex], out var wifiSignal);
							currentIndex++;
							WiFiAP wifi = new WiFiAP(wifiName, wifiMac, wifiSignal);
							wifiList.Add(wifi);
						}
						if (wifiList.Count > 0)
						{
							Logger.PrintLog($"[C05 WiFi] Device {imei} - Found {wifiList.Count} WiFi APs: {string.Join(", ", wifiList.Select((WiFiAP w) => w.MacAddress))}", ConsoleColor.Yellow);
						}
					}
				}
			}
			if (valid == "A")
			{
				Logger.PrintLog($"[C05 Received][UD] Device {imei} - GPS: Lat={latitude:F6}, Lon={longitude:F6}, Speed={speed}, Battery={battery}%", ConsoleColor.Green);
			}
			else
			{
				string posMethod = ((wifiList.Count > 0) ? "WiFi" : ((lbsData != null) ? "LBS" : "None"));
				Logger.PrintLog($"[C05 Received][UD] Device {imei} - No GPS, Positioning method: {posMethod}, Battery={battery}%", ConsoleColor.Yellow);
			}
			if (sosAlert)
			{
				Logger.PrintLog("[C05 UD] Device " + imei + " - SOS ALERT!", ConsoleColor.Red);
			}
			if (DataPool.deviceImeiMaps.TryGetValue(imei, out var device_id) && DataPool.listDevices.TryGetValue(device_id, out DeviceInfo device))
			{
				DateTime utcNow = DateTime.UtcNow;
				DateTime gmt7Now = utcNow.AddHours(7.0);
				DeviceInfo oldDeviceState = device.Clone();
				lock (device)
				{
					device.processor_model = "C05_BRACELET";
					device.UpdateTimeUTC = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
					device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
					if (!string.IsNullOrEmpty(date) && !string.IsNullOrEmpty(time) && date.Length == 6 && time.Length == 6)
					{
						string dateTimeStr = date + time;
						if (DateTime.TryParseExact(dateTimeStr, "yyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var packageDateTime))
						{
							double timezoneMinute = 0.0;
							if (device.Config.IsTimeZoneConfig)
							{
								timezoneMinute = device.Config.TimeZoneMinute;
							}
							DateTime timestampUTC = packageDateTime.AddMinutes(0.0 - timezoneMinute);
							DateTime timestampGMT7 = timestampUTC.AddHours(7.0);
							device.DateTime = timestampGMT7;
							device.Date = device.DateTime.ToString("ddMMyy");
							device.Time = device.DateTime.ToString("HHmmss");
							device.TimestampUTC = new DateTimeOffset(timestampUTC).ToUnixTimeSeconds();
							device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
						}
						device.Valid = valid == "A";
						device.NoGPS = valid != "A";
						if (!device.NoGPS && latitude != 0.0 && longitude != 0.0)
						{
							device.GPS.Latitude = latitude;
							device.GPS.Longitude = longitude;
							device.GPS.Altitude = altitude;
							device.GPS.Speed = speed;
							device.GPS.Heading = direction;
							device.GPS.Satelites = satellites;
							device.CalculateGPSData(oldDeviceState);
						}
						else if (lbsData != null || wifiList.Count > 0)
						{
							if (lbsData != null)
							{
								device.GPS.Lbs = lbsData;
							}
							GeolocationResult geoResult = null;
							try
							{
								if (wifiList.Count > 0)
								{
									Logger.PrintLog($"[C05 Geo] Attempting WiFi positioning for device {imei} with {wifiList.Count} APs", ConsoleColor.Cyan);
									geoResult = GoogleGeoAPI.GetLocation(wifiList, lbsData);
									if (geoResult != null && geoResult.Success)
									{
										Logger.PrintLog($"[C05 Geo] WiFi positioning successful: {geoResult}", ConsoleColor.Green);
									}
								}
								if (geoResult == null && lbsData != null)
								{
									Logger.PrintLog("[C05 Geo] Attempting LBS positioning for device " + imei, ConsoleColor.Cyan);
									geoResult = GoogleGeoAPI.GetLocation(null, lbsData);
									if (geoResult != null && geoResult.Success)
									{
										Logger.PrintLog($"[C05 Geo] LBS positioning successful: {geoResult}", ConsoleColor.Green);
									}
								}
								if (geoResult != null && geoResult.Success)
								{
									double oldLat = device.GPS.Latitude;
									double oldLon = device.GPS.Longitude;
									device.GPS.Latitude = geoResult.Latitude;
									device.GPS.Longitude = geoResult.Longitude;
									device.GPS.Speed = 0.0;
									device.GPS.Heading = direction;
									device.GPS.Satelites = 0;
									if (oldLat != 0.0 && oldLon != 0.0)
									{
										device.CalculateGPSData(oldDeviceState);
									}
									Logger.PrintLog($"[C05 Geo] Updated position for {imei}: Lat={geoResult.Latitude:F6}, Lon={geoResult.Longitude:F6}, Accuracy={geoResult.Accuracy:F1}m", ConsoleColor.Green);
								}
								else
								{
									Logger.PrintError("[C05 Geo] Failed to get position for device " + imei + ", keeping last known position");
								}
							}
							catch (Exception geoEx)
							{
								Logger.PrintError("[C05 Geo] Geolocation error for device " + imei + ": " + geoEx.Message);
							}
						}
						device.General.Direction = direction;
						device.General.Satellite = satellites;
						device.General.GSMSignal = signal;
						device.General.GsmLevel = signal;
						device.General.BatteryPercent = battery;
						device.General.BatteryLevel = battery / 20;
						device.Active = ((!inactive) ? 1 : 0);
						device.General.Status = (device.NoGPS ? Constants.DevStatus.LOST_GPS : ((!(device.GPS.Speed > 0.0)) ? Constants.DevStatus.STOPPED : Constants.DevStatus.RUNNING));
						device.General.InputObj.SOS = (sosAlert ? 1 : 0);
						if (sosAlert)
						{
							device.AlarmType = 1;
						}
						device.CalculateDrivingData(oldDeviceState);
						device.CheckResetSummary(oldDeviceState);
						DeviceInfo clone = device.Clone();
						clone.IsInsertZdata = true;
						DataPool.PushDataToQueue(clone);
						device.need_to_update = true;
					}
					else
					{
						Logger.PrintError($"[C05 UD] Device {imei} - Invalid date/time format (yyMMddHHmmss): date='{date}', time='{time}'");
						DataPool.systemLogInfo["C05_PARSE_ERROR"]++;
					}
					return;
				}
			}
			DataPool.systemLogInfo["C05_UNDEFINED"]++;
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 UD Error] {ex}");
			DataPool.systemLogInfo["C05_PARSE_ERROR"]++;
		}
	}

	private void HandleAlarm(string manufacturer, string deviceId, string[] contentParts, string rawContent)
	{
		try
		{
			string alarmTypeStr = ((contentParts.Length > 1) ? contentParts[1] : "unknown");
			Logger.PrintLog("[C05 Received][AL] Device " + deviceId + " - Alarm: " + alarmTypeStr, ConsoleColor.Red);
			if (!DataPool.deviceImeiMaps.TryGetValue(deviceId, out var device_id) || !DataPool.listDevices.TryGetValue(device_id, out DeviceInfo device))
			{
				return;
			}
			lock (device)
			{
				device.processor_model = "C05_BRACELET";
				device.UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
				switch (alarmTypeStr.ToUpper())
				{
				case "SOS":
					device.AlarmType = 1;
					device.General.InputObj.SOS = 1;
					break;
				case "LOWBATTERY":
				case "LOWBAT":
					device.AlarmType = 2;
					break;
				case "REMOVE":
				case "TAMPER":
					device.AlarmType = 8;
					break;
				default:
					device.AlarmType = 99;
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 AL Error] {ex}");
		}
	}

	private void HandleHeartRate(string manufacturer, string deviceId, string[] contentParts)
	{
		try
		{
			string heartRate = ((contentParts.Length > 1) ? contentParts[1] : "0");
			string hrv = ((contentParts.Length > 2) ? contentParts[2] : "0");
			Logger.PrintLog($"[C05 Received][Heart] Device {deviceId} - Heart Rate: {heartRate} bpm, HRV: {hrv}", ConsoleColor.Magenta);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 Heart Error] {ex}");
		}
	}

	private void HandleTemperature(string manufacturer, string deviceId, string[] contentParts)
	{
		try
		{
			string temperature = ((contentParts.Length > 1) ? contentParts[1] : "0");
			Logger.PrintLog($"[C05 Recieved][Temp] Device {deviceId} - Temperature: {temperature}°C", ConsoleColor.Magenta);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 Temp Error] {ex}");
		}
	}

	private void HandleBloodPressure(string manufacturer, string deviceId, string[] contentParts)
	{
		try
		{
			string systolic = ((contentParts.Length > 1) ? contentParts[1] : "0");
			string diastolic = ((contentParts.Length > 2) ? contentParts[2] : "0");
			Logger.PrintLog($"[C05 Recieved][Blood] Device {deviceId} - Blood Pressure: {systolic}/{diastolic} mmHg", ConsoleColor.Magenta);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 Blood Error] {ex}");
		}
	}

	private void HandleBloodOxygen(string manufacturer, string deviceId, string[] contentParts)
	{
		try
		{
			string spo2 = ((contentParts.Length > 1) ? contentParts[1] : "0");
			Logger.PrintLog($"[C05 Recieved][Oxygen] Device {deviceId} - SpO2: {spo2}%", ConsoleColor.Magenta);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 Oxygen Error] {ex}");
		}
	}

	private void HandleBloodGlucose(string manufacturer, string deviceId, string[] contentParts)
	{
		try
		{
			string glucose = ((contentParts.Length > 1) ? contentParts[1] : "0");
			Logger.PrintLog($"[C05 Recieved][Glucose] Device {deviceId} - Blood Glucose: {glucose} mmol/L", ConsoleColor.Magenta);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 Glucose Error] {ex}");
		}
	}

	private void HandleECG(string manufacturer, string deviceId, string[] contentParts, string rawContent)
	{
		try
		{
			byte[] decodedData = DecodeECGData(Encoding.ASCII.GetBytes(rawContent));
			Logger.PrintLog($"[C05 Recieved][ECG] Device {deviceId} - ECG data received ({decodedData.Length} bytes)", ConsoleColor.Magenta);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 ECG Error] {ex}");
		}
	}

	private byte[] DecodeECGData(byte[] data)
	{
		List<byte> decoded = new List<byte>();
		for (int i = 0; i < data.Length; i++)
		{
			if (data[i] == 125 && i + 1 < data.Length)
			{
				switch (data[i + 1])
				{
				case 1:
					decoded.Add(125);
					i++;
					break;
				case 2:
					decoded.Add(91);
					i++;
					break;
				case 3:
					decoded.Add(93);
					i++;
					break;
				case 4:
					decoded.Add(44);
					i++;
					break;
				case 5:
					decoded.Add(42);
					i++;
					break;
				default:
					decoded.Add(data[i]);
					break;
				}
			}
			else
			{
				decoded.Add(data[i]);
			}
		}
		return decoded.ToArray();
	}

	private void SendResponse(string manufacturer, string deviceId, string content)
	{
		try
		{
			string contentLengthHex = content.Length.ToString("X4");
			string response = $"[{manufacturer}*{deviceId}*{contentLengthHex}*{content}]";
			byte[] responseBytes = Encoding.ASCII.GetBytes(response);
			client.reply(responseBytes);
			Logger.PrintLog("[C05 Response] > " + response);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[C05 SendResponse Error] {ex}");
		}
	}

	private double ParseCoordinate(string coordinate, string direction)
	{
		if (string.IsNullOrEmpty(coordinate) || !double.TryParse(coordinate, out var value))
		{
			return 0.0;
		}
		if (direction == "S" || direction == "W")
		{
			return 0.0 - value;
		}
		return value;
	}

	private string RemovePacketPrefix(string packet)
	{
		if (string.IsNullOrEmpty(packet))
		{
			return packet;
		}
		string[] kNOWN_MANUFACTURERS = KNOWN_MANUFACTURERS;
		foreach (string mfr in kNOWN_MANUFACTURERS)
		{
			int index = packet.IndexOf(mfr, StringComparison.OrdinalIgnoreCase);
			if (index > 0)
			{
				string prefix = packet.Substring(0, index);
				return packet.Substring(index);
			}
			if (index == 0)
			{
				return packet;
			}
		}
		return packet;
	}
}
