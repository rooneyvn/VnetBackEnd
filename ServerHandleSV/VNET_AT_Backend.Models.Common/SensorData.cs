namespace VNET_AT_Backend.Models.Common;

public class SensorData
{
	public long sensor_id { get; set; }

	public double? sensor_value { get; set; }

	public double? percent { get; set; } = 0.0;


	public SensorData(long id, double? value, double? percent = null)
	{
		sensor_id = id;
		sensor_value = value;
		this.percent = percent;
	}
}
