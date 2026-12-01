namespace VNET_AT_Backend.Models.Others;

public class GPSModel
{
	public double Altitude { get; set; }

	public double Latitude { get; set; }

	public double Longitude { get; set; }

	public string LocationInfo { get; set; } = string.Empty;


	public int Satelites { get; set; }

	public int Cource { get; set; }

	public int Dhop { get; set; }

	public string Address { get; set; } = string.Empty;


	public double Distance { get; set; }

	public double Speed { get; set; }

	public double Velocity { get; set; }

	public double Mileage { get; set; }

	public double Heading { get; set; }

	public LBS Lbs { get; set; } = new LBS();


	public long LastTimeGPS { get; set; }

	public GPSModel Clone()
	{
		GPSModel clone = (GPSModel)MemberwiseClone();
		clone.Lbs = Lbs.Clone();
		return clone;
	}
}
