namespace VNET_AT_Backend.Connectors;

public class GeolocationResult
{
	public double Latitude { get; set; }

	public double Longitude { get; set; }

	public double Accuracy { get; set; }

	public bool Success { get; set; }

	public override string ToString()
	{
		return $"Lat={Latitude:F6}, Lon={Longitude:F6}, Accuracy={Accuracy:F1}m";
	}
}
