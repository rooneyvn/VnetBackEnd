using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using MySqlConnector;
using Newtonsoft.Json;

namespace VNET_REPORT_APIS.Models.DeviceData;

public class TollStation
{
	public int Id { get; set; }

	public string Name { get; set; }

	public string StationType { get; set; }

	public string StationZoneType { get; set; }

	public string StationZoneShape { get; set; }

	public double Radius { get; set; }

	public string StationZoneName { get; set; }

	public string Description { get; set; }

	public List<Point> Points { get; set; }

	public TollStation(MySqlDataReader data)
	{
		try
		{
			Id = ((!((DbDataReader)(object)data).IsDBNull("id")) ? data.GetInt32("id") : 0);
			Name = (((DbDataReader)(object)data).IsDBNull("name") ? string.Empty : data.GetString("name").Trim());
			StationType = (((DbDataReader)(object)data).IsDBNull("station_type") ? string.Empty : data.GetString("station_type").Trim());
			StationZoneType = (((DbDataReader)(object)data).IsDBNull("zone_type") ? string.Empty : data.GetString("zone_type").Trim());
			StationZoneShape = (((DbDataReader)(object)data).IsDBNull("shape_type") ? string.Empty : data.GetString("shape_type").Trim());
			StationZoneName = (((DbDataReader)(object)data).IsDBNull("name_zone") ? string.Empty : data.GetString("name_zone").Trim());
			Description = (((DbDataReader)(object)data).IsDBNull("description") ? string.Empty : data.GetString("description").Trim());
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
		}
		catch (Exception ex)
		{
			Program.WriteError("Parse TollStation error with message: " + ex.Message);
		}
	}

	public TollStation()
	{
	}
}
