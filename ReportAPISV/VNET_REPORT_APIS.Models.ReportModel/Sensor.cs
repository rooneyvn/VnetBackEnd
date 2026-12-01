using System.Data;
using System.Data.Common;
using MySqlConnector;
using Newtonsoft.Json;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class Sensor
{
	public long Id { get; set; }

	public string TypeSensor { get; set; }

	public string Name { get; set; }

	public string Parameters { get; set; }

	public double LimitIncrease { get; set; } = 10.0;


	public double LimitDecrease { get; set; } = 10.0;


	public string Unit { get; set; } = string.Empty;


	public long? DeviceId { get; set; }

	public string VehiclePlate { get; set; } = string.Empty;


	public int MinValue { get; set; }

	public int MaxValue { get; set; }

	public string Formula { get; set; } = string.Empty;


	public string ParameterInput { get; set; } = string.Empty;


	public string Username { get; set; }

	public string DeviceName { get; set; }

	public string Imei { get; set; }

	public string CalcMethod { get; set; } = string.Empty;


	public int Round { get; set; }

	public Sensor()
	{
	}

	public Sensor(MySqlDataReader data)
	{
		Id = long.Parse(((DbDataReader)(object)data)["id"].ToString());
		TypeSensor = (((DbDataReader)(object)data).IsDBNull("type_sensor") ? string.Empty : data.GetString("type_sensor").Trim());
		Name = (((DbDataReader)(object)data).IsDBNull("name") ? string.Empty : data.GetString("name").Trim());
		Parameters = (((DbDataReader)(object)data).IsDBNull("parameters") ? string.Empty : data.GetString("parameters").Trim());
		DeviceId = long.Parse(((DbDataReader)(object)data)["device_id"].ToString());
		VehiclePlate = (((DbDataReader)(object)data).IsDBNull("vehicle_plate") ? string.Empty : data.GetString("vehicle_plate").Trim());
		Username = (((DbDataReader)(object)data).IsDBNull("username") ? string.Empty : data.GetString("username").Trim());
		DeviceName = (((DbDataReader)(object)data).IsDBNull("devname") ? string.Empty : data.GetString("devname").Trim());
		Imei = (((DbDataReader)(object)data).IsDBNull("imei") ? string.Empty : data.GetString("imei").Trim());
		VehiclePlate = (((DbDataReader)(object)data).IsDBNull("vehicle_plate") ? string.Empty : data.GetString("vehicle_plate").Trim());
		if (!string.IsNullOrEmpty(Parameters))
		{
			dynamic obj = ((Parameters == null) ? null : JsonConvert.DeserializeObject<object>(Parameters));
			if ((obj != null && obj.max != null) && (double)obj.increase != 0.0)
			{
				LimitIncrease = (double)obj.increase;
			}
			if ((obj != null && obj.min != null) && (double)obj.decrease != 0.0)
			{
				LimitDecrease = (double)obj.decrease;
			}
			if (obj != null && obj.unit != null)
			{
				Unit = (string)obj.unit;
			}
			if (obj != null && obj.formula != null)
			{
				Formula = (string)obj.formula;
			}
			if (obj != null && obj.parameter_name != null)
			{
				ParameterInput = (string)obj.parameter_name;
			}
			if (obj != null && obj.min != null)
			{
				MinValue = (int)obj.min;
			}
			if (obj != null && obj.max != null)
			{
				MaxValue = (int)obj.max;
			}
			if (obj != null && obj.round != null)
			{
				Round = (int)obj.round;
				Round = ((Round == 0) ? 1 : Round);
			}
		}
	}

	public Sensor(long id, string typeSensor, string name, string parameters)
	{
		TypeSensor = typeSensor;
		Name = name;
		Parameters = parameters;
		Id = id;
	}
}
