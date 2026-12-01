namespace VNET_REPORT_APIS.Models.Others;

public class GPSModel
{
	public double Altitude { get; set; }

	public double Latitude { get; set; }

	public double Longitude { get; set; }

	public string LocationInfo { get; set; }

	public int Satelites { get; set; }

	public int Cource { get; set; }

	public int Dhop { get; set; }

	public string Address { get; set; }

	public double Distance { get; set; }

	public double Speed { get; set; }

	public double Velocity { get; set; }

	public double Mileage { get; set; }

	public double Heading { get; set; }

	public LBS Lbs { get; set; } = new LBS();


	public int LastTimeGPS { get; set; }
}
