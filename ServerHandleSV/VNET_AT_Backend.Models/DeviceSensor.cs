using System;
using System.Collections.Generic;
using System.Data;
using MySqlConnector;
using Newtonsoft.Json;

namespace VNET_AT_Backend.Models;

public class DeviceSensor
{
	public long id { get; set; }

	public long device_id { get; set; }

	public string name { get; set; } = string.Empty;


	public SensorParameter? parameters { get; set; }

	public string type_sensor { get; set; } = string.Empty;


	public string description { get; set; } = string.Empty;


	public string create_by { get; set; } = string.Empty;


	public DeviceSensor()
	{
	}

	public DeviceSensor(MySqlDataReader data)
	{
		id = Convert.ToInt64(data["id"]);
		device_id = Convert.ToInt64(data["device_id"]);
		name = data["name"].ToString() ?? string.Empty;
		type_sensor = data["type_sensor"].ToString() ?? string.Empty;
		description = data["description"].ToString() ?? string.Empty;
		create_by = data["create_by"].ToString() ?? string.Empty;
		string parameter_str = data["parameters"].ToString() ?? string.Empty;
		if (!string.IsNullOrEmpty(parameter_str))
		{
			try
			{
				parameters = JsonConvert.DeserializeObject<SensorParameter>(parameter_str) ?? new SensorParameter();
			}
			catch (Exception ex)
			{
				Logger.PrintError("[DeviceSensor] Error when deserialize parameter json: " + ex.Message);
			}
		}
	}

	public (double? value, double? percent) CalculateFuelLevelBySensorValue(double sensorValue)
	{
		double? percent = 0.0;
		try
		{
			if (parameters == null)
			{
				return (null, 0.0);
			}
			if (parameters.max != 0.0)
			{
				percent = sensorValue / parameters.max * 100.0;
			}
			if (percent > 100.0)
			{
				percent = 100.0;
			}
			string calibration = parameters.formula;
			if (string.IsNullOrWhiteSpace(calibration))
			{
				return (sensorValue, percent);
			}
			string[] pairs = calibration.Trim().Split(';');
			List<double> xList = new List<double>();
			List<double> yList = new List<double>();
			string[] array = pairs;
			foreach (string pair in array)
			{
				string[] parts = pair.Split(',');
				if (parts.Length == 2)
				{
					double x = double.Parse(parts[0].Trim());
					double y = double.Parse(parts[1].Trim());
					xList.Add(x);
					yList.Add(y);
				}
			}
			if (xList.Count < 2)
			{
				return (0.0, percent);
			}
			for (int i = 0; i < xList.Count - 1; i++)
			{
				double x2 = xList[i];
				double x3 = xList[i + 1];
				double y2 = yList[i];
				double y3 = yList[i + 1];
				if (sensorValue >= x2 && sensorValue <= x3)
				{
					double interpolatedValue = y2 + (y3 - y2) / (x3 - x2) * (sensorValue - x2);
					return (interpolatedValue, percent);
				}
			}
			if (sensorValue < xList[0])
			{
				double interpolatedValue3 = Math.Round(yList[0], parameters.round, MidpointRounding.AwayFromZero);
				return (interpolatedValue3, percent);
			}
			if (sensorValue > xList[xList.Count - 1])
			{
				double interpolatedValue2 = Math.Round(yList[yList.Count - 1], parameters.round, MidpointRounding.AwayFromZero);
				return (interpolatedValue2, percent);
			}
		}
		catch (Exception)
		{
		}
		return (null, 0.0);
	}

	public double? CalculateTemperatureBySensorValue(double sensor_value)
	{
		try
		{
			string realExpr = parameters.formula.Replace("[value]", sensor_value.ToString());
			double result = (double)new DataTable().Compute(realExpr, null);
			return Math.Round(result, parameters.round, MidpointRounding.AwayFromZero);
		}
		catch (Exception)
		{
		}
		return null;
	}
}
