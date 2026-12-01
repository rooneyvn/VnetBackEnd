namespace VNET_AT_Backend.Connectors;

public class GeolocationResponse
{
	public LocationResponse? location { get; set; }

	public double accuracy { get; set; }
}
