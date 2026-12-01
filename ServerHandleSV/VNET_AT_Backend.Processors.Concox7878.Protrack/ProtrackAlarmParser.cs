namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackAlarmParser
{
	private const int OFFSET_LBS_LENGTH = 18;

	private const int OFFSET_MCC = 19;

	private const int OFFSET_MNC = 21;

	private const int OFFSET_LAC = 23;

	private const int OFFSET_CELL_ID = 25;

	private const int OFFSET_TERMINAL_INFO = 29;

	private const int OFFSET_VOLTAGE_LEVEL = 30;

	private const int OFFSET_GSM_SIGNAL = 31;

	private const int OFFSET_ALARM_TYPE = 32;

	private const int OFFSET_LANGUAGE = 33;

	private const int NETWORK_BLOCK_LENGTH = 11;

	private const int STATUS_BLOCK_LENGTH = 5;

	private const int FULL_INFO_LENGTH = 34;

	private const int MASK_OIL_ELECTRICITY = 128;

	private const int MASK_CHARGING = 4;

	private const int MASK_ACC_HIGH = 2;

	private const int MASK_DEFENSE = 1;

	private const int ALARM_SUMMARY_SHIFT = 3;

	private const int ALARM_SUMMARY_MASK = 7;

	public const byte ALARM_NORMAL = 0;

	public const byte ALARM_SOS = 1;

	public const byte ALARM_POWER_CUT = 2;

	public const byte ALARM_VIBRATION = 3;

	public const byte ALARM_ENTER_FENCE = 4;

	public const byte ALARM_EXIT_FENCE = 5;

	public const byte ALARM_OVER_SPEED = 6;

	public const byte ALARM_MOVING = 9;

	public const byte ALARM_ENTER_GPS_DEAD_ZONE = 10;

	public const byte ALARM_EXIT_GPS_DEAD_ZONE = 11;

	public const byte ALARM_EXTERNAL_POWER_LOW = 14;

	public const byte ALARM_REMOVE = 19;

	public const byte ALARM_ACC_ON = 33;

	public const byte ALARM_ACC_OFF = 34;

	public const byte ALARM_HARSH_DECELERATION = 40;

	public const byte ALARM_HARSH_ACCELERATION = 41;

	public const byte ALARM_COLLISION = 44;

	public const byte ALARM_ROLLOVER = 45;

	public const byte ALARM_HARSH_CORNERING = 46;

	public static ProtrackAlarmData? Parse(ProtrackFrame frame)
	{
		ProtrackGpsBlock block = ProtrackLocationParser.ParseGpsBlock(frame);
		if (block == null)
		{
			return null;
		}
		ProtrackAlarmData data = new ProtrackAlarmData
		{
			time_utc = block.time_utc,
			satellite_count = block.satellite_count,
			latitude = block.latitude,
			longitude = block.longitude,
			speed_kph = block.speed_kph,
			course = block.course,
			gps_positioned = block.gps_positioned
		};
		ApplyNetworkFields(frame, data);
		ApplyStatusFields(frame, data);
		if (frame.info_length > 34)
		{
			data.unknown_extension = ProtrackBytes.ToHex(frame.raw, frame.InfoIndex(34), frame.info_length - 34);
		}
		return data;
	}

	private static void ApplyNetworkFields(ProtrackFrame frame, ProtrackAlarmData data)
	{
		if (frame.HasInfoBytes(18, 11))
		{
			data.lbs_length = frame.raw[frame.InfoIndex(18)];
			data.mcc = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(19));
			data.mnc = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(21));
			data.lac = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(23));
			data.cell_id = ProtrackBytes.ReadUInt32BE(frame.raw, frame.InfoIndex(25));
		}
	}

	private static void ApplyStatusFields(ProtrackFrame frame, ProtrackAlarmData data)
	{
		if (frame.HasInfoBytes(29, 5))
		{
			byte terminalInfo = (data.terminal_info_raw = frame.raw[frame.InfoIndex(29)]);
			data.terminal_alarm_summary = (byte)((uint)(terminalInfo >> 3) & 7u);
			data.oil_electricity_disconnected = (terminalInfo & 0x80) != 0;
			data.charging = (terminalInfo & 4) != 0;
			data.acc_high = (terminalInfo & 2) != 0;
			data.defense_activated = (terminalInfo & 1) != 0;
			data.voltage_level = frame.raw[frame.InfoIndex(30)];
			data.gsm_signal_level = frame.raw[frame.InfoIndex(31)];
			data.alarm_type = frame.raw[frame.InfoIndex(32)];
			data.language = frame.raw[frame.InfoIndex(33)];
		}
	}

	public static Constants.EventType MapAlarmType(byte alarmType)
	{
		return alarmType switch
		{
			1 => Constants.EventType.sos, 
			2 => Constants.EventType.external_power_cut, 
			3 => Constants.EventType.shock, 
			4 => Constants.EventType.geofence_in, 
			5 => Constants.EventType.geofence_out, 
			6 => Constants.EventType.overspeed, 
			9 => Constants.EventType.moving, 
			10 => Constants.EventType.enter_gps_dead, 
			11 => Constants.EventType.exit_gps_dead, 
			14 => Constants.EventType.external_power_low, 
			33 => Constants.EventType.ignition_on, 
			34 => Constants.EventType.ignition_off, 
			_ => Constants.EventType.none, 
		};
	}
}
