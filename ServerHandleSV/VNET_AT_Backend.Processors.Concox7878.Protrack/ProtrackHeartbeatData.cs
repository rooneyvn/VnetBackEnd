namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackHeartbeatData
{
	public byte terminal_info_raw { get; set; }

	public bool oil_electricity_disconnected { get; set; }

	public bool gps_tracking_on { get; set; }

	public bool charging { get; set; }

	public bool acc_high { get; set; }

	public bool defense_activated { get; set; }

	public byte voltage_level { get; set; }

	public byte gsm_signal_level { get; set; }

	public ushort language_extended_raw { get; set; }
}
