using System;
using System.Collections.Generic;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackLbsData
{
	public DateTime time_utc { get; set; } = DateTime.MinValue;


	public byte timing_advance { get; set; }

	public ushort mcc { get; set; }

	public byte mnc { get; set; }

	public byte cell_number { get; set; }

	public List<ProtrackCell> cells { get; set; } = new List<ProtrackCell>();

}
