using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using MySqlConnector;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Models.DeviceData;

namespace VNET_REPORT_APIS.Models;

public class GeoLocation
{
	public long Id { get; set; }

	public string Name { get; set; }

	public string Type { get; set; }

	public double Radius { get; set; }

	public List<Point> Points { get; set; }

	public GeoLocation(MySqlDataReader data)
	{
		try
		{
			Id = ((!((DbDataReader)(object)data).IsDBNull("id")) ? data.GetInt32("id") : 0);
			Name = (((DbDataReader)(object)data).IsDBNull("name") ? string.Empty : data.GetString("name").Trim());
			Type = (((DbDataReader)(object)data).IsDBNull("type") ? string.Empty : data.GetString("type").Trim());
			Radius = (((DbDataReader)(object)data).IsDBNull("radius") ? 0.0 : data.GetDouble("radius"));
			string pointsString = string.Empty;
			if (!((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("points")))
			{
				pointsString = ((DbDataReader)(object)data)["points"].ToString().Trim();
			}
			if (!string.IsNullOrEmpty(pointsString))
			{
				Points = JsonConvert.DeserializeObject<List<Point>>(pointsString);
			}
			else
			{
				Points = new List<Point>();
			}
			if (Points == null || Points.Count < 1)
			{
				throw new Exception("Points list is empty");
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("Parse Location error with message: " + ex.Message);
		}
	}
}
