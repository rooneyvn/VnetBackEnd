namespace VNET_AT_Backend.Models;

public class SensorParameter
{
	public double max { get; set; }

	public double min { get; set; }

	public string type { get; set; } = string.Empty;


	public string unit { get; set; } = string.Empty;


	public int round { get; set; }

	public double offset { get; set; }

	public double decrease { get; set; }

	public double increase { get; set; }

	public string typeSensor { get; set; } = string.Empty;


	public bool show_on_map { get; set; }

	public string parameter_name { get; set; } = string.Empty;


	public string formula { get; set; } = string.Empty;

}
