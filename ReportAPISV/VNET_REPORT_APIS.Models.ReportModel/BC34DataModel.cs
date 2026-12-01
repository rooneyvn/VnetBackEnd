namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC34DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string Username { get; set; }

	public string DeviceName { get; set; }

	public string Imei { get; set; }

	public string DeviceType { get; set; }

	public string SensorName { get; set; }

	public string CalcMethod { get; set; } = string.Empty;


	public string ParameterInput { get; set; }

	public string SensorType { get; set; }

	public string ParameterConfig { get; set; }

	public double? MinValue { get; set; }

	public double? MaxValue { get; set; }

	public double? MinDecrease { get; set; }

	public double? MaxIncrease { get; set; }

	public BC34DataModel(Sensor sensor, int Number)
	{
		setValid(valid: true);
		No = Number;
		Username = sensor.Username;
		DeviceName = sensor.DeviceName;
		Imei = sensor.Imei;
		SensorName = sensor.Name;
		ParameterInput = sensor.ParameterInput;
		SensorType = sensor.TypeSensor;
		ParameterConfig = sensor.Formula;
		MinValue = sensor.MinValue;
		MaxValue = sensor.MaxValue;
		MinDecrease = sensor.LimitDecrease;
		MaxIncrease = sensor.LimitIncrease;
	}
}
