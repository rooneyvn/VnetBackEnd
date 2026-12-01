using System;
using System.Collections.Generic;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackWifiData
{
	public DateTime time_utc { get; set; } = DateTime.MinValue;


	public ushort mcc { get; set; }

	public ushort mnc { get; set; }

	public ushort lac { get; set; }

	public uint cell_id { get; set; }

	public byte rssi { get; set; }

	public List<ProtrackCell> neighbor_cells { get; set; } = new List<ProtrackCell>();


	public byte timing_advance { get; set; }

	public byte wifi_number { get; set; }

	public List<ProtrackWifiAp> wifi_aps { get; set; } = new List<ProtrackWifiAp>();

}
