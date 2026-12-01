namespace VNET_AT_Backend.Models.Others;

public class OBDModel
{
	public string vin_number { get; set; }

	public string VinNumber { get; set; }

	public int engine_temperature { get; set; }

	public int fuel_pressure { get; set; }

	public int intake_manifold_absolute_pressure { get; set; }

	public int engine_rpm { get; set; }

	public int vehicle_speed { get; set; }

	public int intake_air_temperature { get; set; }

	public int throttle_position { get; set; }

	public int run_time_since_engine_start { get; set; }

	public int engine_oil_temperature { get; set; }

	public int engine_coolant_temperature { get; set; }

	public int fuel_tank_level { get; set; }

	public OBDModel Clone()
	{
		return (OBDModel)MemberwiseClone();
	}
}
