using System;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackAlarmData
{
	public DateTime time_utc { get; set; } = DateTime.MinValue;


	public int satellite_count { get; set; }

	public double latitude { get; set; }

	public double longitude { get; set; }

	public int speed_kph { get; set; }

	public int course { get; set; }

	public bool gps_positioned { get; set; }

	public byte lbs_length { get; set; }

	public ushort mcc { get; set; }

	public ushort mnc { get; set; }

	public ushort lac { get; set; }

	public uint cell_id { get; set; }

	public byte terminal_info_raw { get; set; }

	public byte terminal_alarm_summary { get; set; }

	public bool oil_electricity_disconnected { get; set; }

	public bool charging { get; set; }

	public bool acc_high { get; set; }

	public bool defense_activated { get; set; }

	public byte voltage_level { get; set; }

	public byte gsm_signal_level { get; set; }

	public byte alarm_type { get; set; }

	public byte language { get; set; }

	public string unknown_extension { get; set; } = string.Empty;

}
