using System;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackGpsBlock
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
}
