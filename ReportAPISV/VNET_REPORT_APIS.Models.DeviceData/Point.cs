using System.Text.Json.Serialization;

namespace VNET_REPORT_APIS.Models.DeviceData;

public class Point
{
	[JsonPropertyName("lat")]
	public double Lat { get; set; }

	[JsonPropertyName("lng")]
	public double Lng { get; set; }
}
