using System;

namespace VNET_AT_Backend.Connectors;

public class TrackingvnTempInfo
{
	public string Title { get; set; } = string.Empty;


	public byte Status { get; set; }

	public double? Battery { get; set; }

	public byte? Humidity { get; set; }

	public byte? RSSI { get; set; }

	public float? Temp { get; set; }

	public DateTime? Time { get; set; }

	public string Alert { get; set; } = string.Empty;

}
