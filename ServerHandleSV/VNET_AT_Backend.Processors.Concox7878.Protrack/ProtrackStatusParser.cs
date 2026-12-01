namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackStatusParser
{
	private const int LOGIN_OFFSET_TERMINAL_ID = 0;

	private const int LOGIN_OFFSET_MODEL_CODE = 8;

	private const int LOGIN_OFFSET_TIMEZONE = 10;

	private const int LOGIN_MIN_INFO_LENGTH = 12;

	private const int TERMINAL_ID_LENGTH = 8;

	private const int MODEL_CODE_LENGTH = 2;

	private const int TIMEZONE_MAGNITUDE_SHIFT = 4;

	private const double TIMEZONE_SCALE = 100.0;

	private const ushort MASK_TIMEZONE_WEST = 8;

	private const ushort MASK_LANGUAGE_CHINESE = 2;

	private const ushort MASK_LANGUAGE_ENGLISH = 1;

	private const int HEARTBEAT_OFFSET_TERMINAL_INFO = 0;

	private const int HEARTBEAT_OFFSET_VOLTAGE = 1;

	private const int HEARTBEAT_OFFSET_GSM = 2;

	private const int HEARTBEAT_OFFSET_LANGUAGE = 3;

	private const int HEARTBEAT_MIN_INFO_LENGTH = 5;

	private const int MASK_OIL_ELECTRICITY = 128;

	private const int MASK_GPS_TRACKING = 64;

	private const int MASK_CHARGING = 4;

	private const int MASK_ACC_HIGH = 2;

	private const int MASK_DEFENSE = 1;

	public const byte INFO_TYPE_EXTERNAL_VOLTAGE = 0;

	public const byte INFO_TYPE_SIM_IDENTITY = 10;

	private const int INFO_OFFSET_TYPE = 0;

	private const int INFO_OFFSET_CONTENT = 1;

	private const int EXTERNAL_VOLTAGE_LENGTH = 2;

	private const double EXTERNAL_VOLTAGE_DIVISOR = 100.0;

	private const int SIM_IMEI_LENGTH = 8;

	private const int SIM_IMSI_LENGTH = 8;

	private const int SIM_ICCID_LENGTH = 10;

	private const int SIM_IDENTITY_LENGTH = 26;

	private static readonly double[] BATTERY_PERCENT_BY_LEVEL = new double[7] { 0.0, 0.0, 0.0, 25.0, 50.0, 75.0, 100.0 };

	public static ProtrackLoginData? ParseLogin(ProtrackFrame frame)
	{
		if (!frame.HasInfoBytes(0, 12))
		{
			return null;
		}
		ushort timezoneRaw = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(10));
		double timezoneHours = (double)(timezoneRaw >> 4) / 100.0;
		if ((timezoneRaw & 8u) != 0)
		{
			timezoneHours = 0.0 - timezoneHours;
		}
		return new ProtrackLoginData
		{
			imei = ProtrackBytes.DecodeTerminalId(frame.raw, frame.InfoIndex(0)),
			model_code = ProtrackBytes.ToHex(frame.raw, frame.InfoIndex(8), 2),
			timezone_raw = timezoneRaw,
			timezone_hours = timezoneHours,
			is_chinese = ((timezoneRaw & 2) != 0),
			is_english = ((timezoneRaw & 1) != 0)
		};
	}

	public static ProtrackHeartbeatData? ParseHeartbeat(ProtrackFrame frame)
	{
		if (!frame.HasInfoBytes(0, 5))
		{
			return null;
		}
		byte terminalInfo = frame.raw[frame.InfoIndex(0)];
		return new ProtrackHeartbeatData
		{
			terminal_info_raw = terminalInfo,
			oil_electricity_disconnected = ((terminalInfo & 0x80) != 0),
			gps_tracking_on = ((terminalInfo & 0x40) != 0),
			charging = ((terminalInfo & 4) != 0),
			acc_high = ((terminalInfo & 2) != 0),
			defense_activated = ((terminalInfo & 1) != 0),
			voltage_level = frame.raw[frame.InfoIndex(1)],
			gsm_signal_level = frame.raw[frame.InfoIndex(2)],
			language_extended_raw = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(3))
		};
	}

	public static ProtrackInfoTransData? ParseInfoTransmission(ProtrackFrame frame)
	{
		if (!frame.HasInfoBytes(0, 1))
		{
			return null;
		}
		ProtrackInfoTransData data = new ProtrackInfoTransData
		{
			information_type = frame.raw[frame.InfoIndex(0)]
		};
		int contentLength = frame.info_length - 1;
		if (contentLength > 0)
		{
			data.raw_content_hex = ProtrackBytes.ToHex(frame.raw, frame.InfoIndex(1), contentLength);
		}
		if (data.information_type == 0)
		{
			ApplyExternalVoltage(frame, data);
		}
		else if (data.information_type == 10)
		{
			ApplySimIdentity(frame, data);
		}
		return data;
	}

	private static void ApplyExternalVoltage(ProtrackFrame frame, ProtrackInfoTransData data)
	{
		if (frame.HasInfoBytes(1, 2))
		{
			ushort raw = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(1));
			data.has_external_voltage = true;
			data.external_voltage = (double)(int)raw / 100.0;
		}
	}

	private static void ApplySimIdentity(ProtrackFrame frame, ProtrackInfoTransData data)
	{
		if (frame.HasInfoBytes(1, 26))
		{
			int offset = frame.InfoIndex(1);
			data.imei = ProtrackBytes.ToHex(frame.raw, offset, 8);
			data.imsi = ProtrackBytes.ToHex(frame.raw, offset + 8, 8);
			data.iccid = ProtrackBytes.ToHex(frame.raw, offset + 8 + 8, 10);
		}
	}

	public static double ParseBatteryPercent(int voltageLevel)
	{
		if (voltageLevel < 0 || voltageLevel >= BATTERY_PERCENT_BY_LEVEL.Length)
		{
			return 0.0;
		}
		return BATTERY_PERCENT_BY_LEVEL[voltageLevel];
	}
}
