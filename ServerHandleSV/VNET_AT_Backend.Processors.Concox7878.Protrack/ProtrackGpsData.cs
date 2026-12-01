using System;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackGpsData
{
	public DateTime time_utc { get; set; } = DateTime.MinValue;


	public int gps_info_length { get; set; }

	public int satellite_count { get; set; }

	public double latitude { get; set; }

	public double longitude { get; set; }

	public int speed_kph { get; set; }

	public int course { get; set; }

	public bool gps_positioned { get; set; }

	public bool differential_positioning { get; set; }

	public ushort mcc { get; set; }

	public ushort mnc { get; set; }

	public ushort lac { get; set; }

	public uint cell_id { get; set; }

	public bool acc_high { get; set; }

	public byte upload_mode { get; set; }

	public bool is_reupload { get; set; }

	public bool has_mileage { get; set; }

	public uint mileage_meters { get; set; }

	public string unknown_extension { get; set; } = string.Empty;

}
