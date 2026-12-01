using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using VNET_AT_Backend.DAO;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.Common;
using VNET_AT_Backend.Models.DeviceData;

namespace VNET_AT_Backend.TransferModule.C08;

public static class C08TransferService
{
	public const string TopicDriver = "DRIVER";

	public const string TopicVehicle = "VEHICLE";

	private static C08KafkaProducer? _producer;

	private static bool _enabled;

	private const int GSHT_MOVING_THROTTLE_SECONDS = 15;

	private const int GSHT_STOPPED_THROTTLE_SECONDS = 900;

	private static readonly ConcurrentDictionary<string, int> _lastGshtSentAtUtc = new ConcurrentDictionary<string, int>();

	public const int RESEND_MAX_RANGE_DAYS = 7;

	public const string RESEND_TIME_FORMAT = "yyyy-MM-dd HH:mm:ss";

	private const int RESEND_BATCH_SIZE = 500;

	private static readonly ConcurrentDictionary<long, byte> _resendingDevices = new ConcurrentDictionary<long, byte>();

	public static string ProviderID { get; private set; } = string.Empty;


	public static string TaxCode { get; private set; } = string.Empty;


	public static string CompanyName { get; private set; } = string.Empty;


	public static string TopicGsht => "GSHT_" + ProviderID;

	public static string TopicMedia => "MEDIA_" + ProviderID;

	public static bool IsEnabled
	{
		get
		{
			if (_enabled && _producer != null && _producer.IsInitialized)
			{
				return !_manualOverrideDisabled;
			}
			return false;
		}
	}

	private static bool _manualOverrideDisabled { get; set; }

	public static bool IsManuallyDisabled => _manualOverrideDisabled;

	public static int TrackedDeviceCount => _lastGshtSentAtUtc.Count;

	public static bool Initialize(string bootstrapServers, string providerId, string taxCode, string companyName)
	{
		if (string.IsNullOrEmpty(bootstrapServers) || string.IsNullOrEmpty(providerId))
		{
			Logger.PrintLog("[C08] TransferService disabled: missing BootstrapServers or ProviderID in config.", ConsoleColor.Yellow);
			_enabled = false;
			return false;
		}
		ProviderID = providerId;
		TaxCode = taxCode;
		CompanyName = companyName;
		_producer = new C08KafkaProducer(bootstrapServers);
		_enabled = _producer.TryInitialize();
		return _enabled;
	}

	public static void SafeFireAndForget(Task task)
	{
		task.ContinueWith(delegate(Task t)
		{
			Logger.PrintError("[C08] Unhandled background error: " + t.Exception?.GetBaseException().Message);
		}, TaskContinuationOptions.OnlyOnFaulted);
	}

	public static bool IsProcessorAllowed(string processorModel)
	{
		return processorModel switch
		{
			"TG102_TCP_COMMON" => true, 
			"TG102_TCP" => true, 
			"AITHINGS" => true, 
			"SMBOX" => true, 
			"KAFKA" => true, 
			"RABBIT_TCP" => true, 
			"EV04" => true, 
			"EV04_TCP" => true, 
			"EV04_TCP_COMMON" => true, 
			"PROTRACK_TCP" => true, 
			"WETRACK" => true, 
			"TCT" => true, 
			"TRACKINGVN" => true, 
			"C05_BRACELET" => true, 
			_ => false, 
		};
	}

	public static async Task SendDriverBatchAsync(List<ZDriver> zdrivers)
	{
		if (!IsEnabled || zdrivers.Count == 0)
		{
			return;
		}
		try
		{
			List<(string, string)> messages = new List<(string, string)>();
			HashSet<string> sent = new HashSet<string>();
			foreach (ZDriver zd in zdrivers)
			{
				if (!string.IsNullOrEmpty(zd.driver_license) && IsProcessorAllowed(zd.processor_model) && sent.Add(zd.driver_license))
				{
					messages.Add(("DRIVER", new C08DriverMessage
					{
						driver_license_number = zd.driver_license,
						full_name = (zd.driver_name ?? string.Empty),
						update_time = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
						message_type = 2,
						provider_id = ProviderID
					}.ToString()));
				}
			}
			if (messages.Count > 0)
			{
				await _producer.ProduceBatchAsync(messages);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("[C08] SendDriverBatchAsync error: " + ex.Message);
		}
	}

	public static async Task SendGshtBatchAsync(List<ZData> zdatas)
	{
		if (!IsEnabled || zdatas.Count == 0)
		{
			return;
		}
		try
		{
			List<(string topic, string message)> messages = new List<(string, string)>(zdatas.Count);
			int throttledCount = 0;
			foreach (ZData z in zdatas)
			{
				if (z.latitude != 0.0 && z.longitude != 0.0 && IsProcessorAllowed(z.processor_model))
				{
					if (!ShouldSendGsht(z.device_imei, z.speed, z.timestamp_utc))
					{
						throttledCount++;
					}
					else
					{
						messages.Add((TopicGsht, BuildGshtMessage(z).ToString()));
					}
				}
			}
			if (messages.Count > 0)
			{
				await _producer.ProduceBatchAsync(messages);
				if (throttledCount > 0)
				{
					Logger.PrintLog($"[C08] GSHT: sent {messages.Count}, throttled {throttledCount} (tan suat).", ConsoleColor.Cyan);
				}
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("[C08] SendGshtBatchAsync error: " + ex.Message);
		}
	}

	private static bool ShouldSendGsht(string deviceImei, double speed, int timestampUtc)
	{
		if (_lastGshtSentAtUtc.TryGetValue(deviceImei, out var lastSentUtc) && IsGshtThrottled(lastSentUtc, speed, timestampUtc))
		{
			return false;
		}
		_lastGshtSentAtUtc[deviceImei] = timestampUtc;
		return true;
	}

	public static bool IsGshtThrottled(int lastSentUtc, double speed, int timestampUtc)
	{
		int throttleSeconds = ((speed > 0.0) ? 15 : 900);
		return timestampUtc - lastSentUtc < throttleSeconds;
	}

	public static C08GshtMessage BuildGshtMessage(ZData z)
	{
		return new C08GshtMessage
		{
			license_plate = (string.IsNullOrEmpty(z.number_plate) ? z.device_imei : z.number_plate),
			timestamp = z.timestamp_utc,
			speed = z.speed,
			location = $"{z.latitude},{z.longitude}",
			driver_license_number = (z.driver_code ?? string.Empty),
			tax_code = TaxCode,
			provider_id = ProviderID,
			transport_business_unit = CompanyName,
			business_type = C08EnumHelper.MapBusinessType(z.car_type_name, z.transport_type_code)
		};
	}

	public static async Task SendMediaAsync(C08MediaMessage msg)
	{
		if (IsEnabled)
		{
			await _producer.ProduceAsync(TopicMedia, msg.ToString());
		}
	}

	public static (bool applied, string message) SetManualOverride(bool disable)
	{
		_manualOverrideDisabled = disable;
		if (!disable && !_enabled)
		{
			return (false, "Khong the bat: module chua duoc khoi tao thanh cong tu config (thieu C08_KAFKA_SERVERS/C08_PROVIDER_ID). Toggle se khong co tac dung cho den khi cau hinh dung va restart server.");
		}
		return (true, disable ? "Da tat C08 transfer (runtime, khong persist)." : "Da bat lai C08 transfer.");
	}

	public static object GetStatus()
	{
		dynamic topics = new ExpandoObject();
		topics.gsht = TopicGsht;
		topics.driver = "DRIVER";
		topics.vehicle = "VEHICLE";
		topics.media = TopicMedia;
		dynamic rs = new ExpandoObject();
		rs.enabled = IsEnabled;
		rs.manually_disabled = _manualOverrideDisabled;
		rs.configured = _enabled;
		rs.producer_initialized = _producer != null && _producer.IsInitialized;
		rs.provider_id = ProviderID;
		rs.topics = topics;
		rs.topic_stats = BuildTopicStats();
		rs.tracked_devices_count = TrackedDeviceCount;
		rs.allowed_processors = GetAllowedProcessors();
		return rs;
	}

	private static ExpandoObject BuildTopicStats()
	{
		dynamic stats = new ExpandoObject();
		stats.gsht = _producer?.GetTopicStat(TopicGsht) ?? new C08TopicStatSnapshot();
		stats.driver = _producer?.GetTopicStat("DRIVER") ?? new C08TopicStatSnapshot();
		stats.vehicle = _producer?.GetTopicStat("VEHICLE") ?? new C08TopicStatSnapshot();
		stats.media = _producer?.GetTopicStat(TopicMedia) ?? new C08TopicStatSnapshot();
		return stats;
	}

	private static List<string> GetAllowedProcessors()
	{
		string[] all = new string[14]
		{
			"TG102_TCP_COMMON", "TG102_TCP", "AITHINGS", "SMBOX", "KAFKA", "RABBIT_TCP", "EV04", "EV04_TCP", "EV04_TCP_COMMON", "PROTRACK_TCP",
			"WETRACK", "TCT", "TRACKINGVN", "C05_BRACELET"
		};
		return all.Where(IsProcessorAllowed).ToList();
	}

	public static (object body, int httpStatus) GetHealth()
	{
		dynamic rs = new ExpandoObject();
		if (_manualOverrideDisabled)
		{
			rs.status = "disabled";
			rs.reason = "Da tat thu cong qua API (POST /v1/C08/toggle?enabled=false).";
			return (rs, 200);
		}
		if (!_enabled)
		{
			rs.status = "disabled";
			rs.reason = "Chua duoc cau hinh (thieu C08_KAFKA_SERVERS hoac C08_PROVIDER_ID trong config.txt).";
			return (rs, 200);
		}
		if (_producer != null && _producer.IsInitialized)
		{
			rs.status = "healthy";
			rs.reason = null;
			return (rs, 200);
		}
		rs.status = "unhealthy";
		rs.reason = _producer?.LastInitError ?? "Kafka producer chua duoc khoi tao.";
		return (rs, 503);
	}

	public static async Task<(C08ResendResult? result, int httpStatus, string message)> ResendGshtAsync(C08ResendRequest request)
	{
		if (!IsEnabled)
		{
			return (null, 503, "C08 dang tat hoac chua khoi tao.");
		}
		if (!TryParseResendRange(request, out DateTime from, out DateTime to, out string error))
		{
			return (null, 400, error);
		}
		if (!DataPool.listDevices.TryGetValue(request.device_id, out DeviceInfo device))
		{
			return (null, 404, $"Khong tim thay device_id={request.device_id}.");
		}
		if (!string.IsNullOrEmpty(device.processor_model) && !IsProcessorAllowed(device.processor_model))
		{
			return (null, 400, "Processor `" + device.processor_model + "` khong duoc phep gui len C08.");
		}
		if (!_resendingDevices.TryAdd(request.device_id, 0))
		{
			return (null, 409, $"Device {request.device_id} dang duoc truyen bu, vui long cho.");
		}
		try
		{
			return (await RunResendGshtAsync(request, device, from, to), 200, "OK");
		}
		catch (Exception ex)
		{
			Logger.PrintError($"[C08] ResendGshtAsync error device_id={request.device_id} from={request.from} to={request.to}: {ex.Message}");
			return (null, 500, ex.Message);
		}
		finally
		{
			_resendingDevices.TryRemove(request.device_id, out var _);
		}
	}

	public static bool TryParseResendRange(C08ResendRequest request, out DateTime from, out DateTime to, out string error)
	{
		from = (to = default(DateTime));
		error = string.Empty;
		if (request.device_id <= 0)
		{
			error = "device_id khong hop le.";
			return false;
		}
		if (!TryParseGmt7(request.from, out from) || !TryParseGmt7(request.to, out to))
		{
			error = "from/to phai co dinh dang `yyyy-MM-dd HH:mm:ss`.";
			return false;
		}
		if (from > to)
		{
			error = "from phai nho hon hoac bang to.";
			return false;
		}
		if ((to - from).TotalDays > 7.0)
		{
			error = $"Khoang thoi gian toi da {7} ngay.";
			return false;
		}
		return true;
	}

	private static bool TryParseGmt7(string value, out DateTime result)
	{
		bool ok = DateTime.TryParseExact(value?.Trim(), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
		if (ok)
		{
			result = DateTime.SpecifyKind(result, DateTimeKind.Utc);
		}
		return ok;
	}

	private static async Task<C08ResendResult> RunResendGshtAsync(C08ResendRequest request, DeviceInfo device, DateTime from, DateTime to)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		C08ResendResult result = new C08ResendResult
		{
			device_id = request.device_id,
			from = request.from,
			to = request.to
		};
		List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(request.device_id, from, to);
		List<(string topic, string message)> messages = PrepareResendMessages(zdatas, device, request.prev_sent_timestamp_utc, result);
		for (int i = 0; i < messages.Count; i += 500)
		{
			List<(string topic, string message)> batch = messages.Skip(i).Take(500).ToList();
			int ok = await _producer.ProduceBatchAsync(batch);
			result.sent_success += ok;
			result.sent_failed += batch.Count - ok;
		}
		result.elapsed_ms = stopwatch.ElapsedMilliseconds;
		Logger.PrintLog($"[C08] Resend GSHT device_id={result.device_id} {result.from} -> {result.to}: points={result.total_points}, success={result.sent_success}, failed={result.sent_failed}, throttled={result.throttled}, invalid_location={result.skipped_invalid_location}, {result.elapsed_ms}ms", ConsoleColor.Cyan);
		return result;
	}

	public static List<(string topic, string message)> PrepareResendMessages(List<ZData> zdatas, DeviceInfo device, int prevSentUtc, C08ResendResult result)
	{
		List<(string, string)> messages = new List<(string, string)>(zdatas.Count);
		int lastSentUtc = prevSentUtc;
		result.total_points = zdatas.Count;
		foreach (ZData z2 in zdatas.OrderBy((ZData z) => z.timestamp_utc))
		{
			if (z2.latitude == 0.0 || z2.longitude == 0.0)
			{
				result.skipped_invalid_location++;
				continue;
			}
			if (lastSentUtc > 0 && IsGshtThrottled(lastSentUtc, z2.speed, z2.timestamp_utc))
			{
				result.throttled++;
				continue;
			}
			z2.number_plate = device.NumberPlate ?? string.Empty;
			z2.car_type_name = device.CarTypeName ?? string.Empty;
			z2.transport_type_code = device.TransportType?.Code ?? string.Empty;
			if (string.IsNullOrEmpty(z2.device_imei))
			{
				z2.device_imei = device.IMEI;
			}
			messages.Add((TopicGsht, BuildGshtMessage(z2).ToString()));
			lastSentUtc = z2.timestamp_utc;
		}
		result.last_sent_timestamp_utc = lastSentUtc;
		return messages;
	}

	public static async Task SendVehicleBatchAsync(List<DeviceInfo> newDevices, List<DeviceInfo> updatedDevices)
	{
		if (!IsEnabled)
		{
			return;
		}
		try
		{
			List<(string, string)> messages = new List<(string, string)>(newDevices.Count + updatedDevices.Count);
			int sentNew = 0;
			foreach (DeviceInfo device2 in newDevices)
			{
				if (BuildVehicleMessage(device2, 1, messages))
				{
					sentNew++;
				}
			}
			int sentUpdated = 0;
			foreach (DeviceInfo device in updatedDevices)
			{
				if (BuildVehicleMessage(device, 2, messages))
				{
					sentUpdated++;
				}
			}
			if (messages.Count > 0)
			{
				await _producer.ProduceBatchAsync(messages);
				Logger.PrintLog($"[C08] Sent VEHICLE: {sentNew}/{newDevices.Count} new, {sentUpdated}/{updatedDevices.Count} updated.", ConsoleColor.Cyan);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("[C08] SendVehicleBatchAsync error: " + ex.Message);
		}
	}

	private static bool BuildVehicleMessage(DeviceInfo device, int messageType, List<(string, string)> messages)
	{
		if (string.IsNullOrEmpty(device.NumberPlate) && string.IsNullOrEmpty(device.IMEI))
		{
			return false;
		}
		if (!IsProcessorAllowed(device.processor_model))
		{
			return false;
		}
		string numberPlate = (string.IsNullOrEmpty(device.NumberPlate) ? device.IMEI : device.NumberPlate);
		string installDate = (device.ActiveDate.HasValue ? device.ActiveDate.Value.ToString("yyyy-MM-dd") : "null");
		C08VehicleMessage msg = new C08VehicleMessage
		{
			license_plate = numberPlate,
			business_type = C08EnumHelper.MapBusinessType(device.CarTypeName, device.TransportType.Code),
			driver_license_number = (device.Driver.driver_license ?? string.Empty),
			tax_code = TaxCode,
			compliance_device_number = device.IMEI,
			compliance_device_type = device.DevTypeName,
			device_id = device.IMEI,
			sim_number = device.Simno,
			installation_date = installDate,
			chassis_number = (device.Utilities?.Obd?.VinNumber ?? string.Empty),
			load_capacity = 0.0,
			update_time = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
			message_type = messageType,
			provider_id = ProviderID
		};
		messages.Add(("VEHICLE", msg.ToString()));
		return true;
	}
}
