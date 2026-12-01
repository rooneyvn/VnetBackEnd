using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using MySqlConnector;
using Newtonsoft.Json;

namespace VNET_REPORT_APIS.Models;

public class VitriotoLocation
{
	public int id { get; set; }

	public string name { get; set; } = string.Empty;


	public string username { get; set; } = string.Empty;


	public int? location_type_id { get; set; }

	public string type { get; set; } = string.Empty;


	public string? description { get; set; } = string.Empty;


	public short? active { get; set; }

	public double? radius { get; set; }

	public string? color { get; set; } = string.Empty;


	public string? encoded_points { get; set; } = string.Empty;


	public double? sw_lat { get; set; }

	public double? sw_lng { get; set; }

	public double? ne_lat { get; set; }

	public double? ne_lng { get; set; }

	public List<PointLocation> points { get; set; } = new List<PointLocation>();


	public int? fill { get; set; }

	public string? fill_color { get; set; } = string.Empty;


	public double? fill_opacity { get; set; }

	public double? opacity { get; set; }

	public int? stroke { get; set; }

	public int? weight { get; set; }

	public DateTime? created_at { get; set; }

	public DateTime? edited_at { get; set; }

	public string? address { get; set; } = string.Empty;


	public string? created_by { get; set; } = string.Empty;


	public string? edited_by { get; set; } = string.Empty;


	public VitriotoLocation()
	{
	}

	public VitriotoLocation(MySqlDataReader data)
	{
		id = data.GetInt32("id");
		name = data.GetString("name");
		username = data.GetString("username");
		location_type_id = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("location_type_id")) ? null : new int?(data.GetInt32("location_type_id")));
		type = data.GetString("type");
		description = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("description")) ? null : data.GetString("description"));
		active = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("active")) ? null : new short?(data.GetInt16("active")));
		radius = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("radius")) ? null : new double?(data.GetDouble("radius")));
		color = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("color")) ? null : data.GetString("color"));
		encoded_points = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("encoded_points")) ? null : data.GetString("encoded_points"));
		sw_lat = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("sw_lat")) ? null : new double?(data.GetDouble("sw_lat")));
		sw_lng = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("sw_lng")) ? null : new double?(data.GetDouble("sw_lng")));
		ne_lat = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("ne_lat")) ? null : new double?(data.GetDouble("ne_lat")));
		ne_lng = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("ne_lng")) ? null : new double?(data.GetDouble("ne_lng")));
		points = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("points")) ? new List<PointLocation>() : JsonConvert.DeserializeObject<List<PointLocation>>(data.GetString("points")));
		fill = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("fill")) ? null : new int?(data.GetInt32("fill")));
		fill_color = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("fill_color")) ? null : data.GetString("fill_color"));
		fill_opacity = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("fill_opacity")) ? null : new double?(data.GetDouble("fill_opacity")));
		opacity = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("opacity")) ? null : new double?(data.GetDouble("opacity")));
		stroke = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("stroke")) ? null : new int?(data.GetInt32("stroke")));
		weight = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("weight")) ? null : new int?(data.GetInt32("weight")));
		created_at = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("created_at")) ? null : new DateTime?(data.GetDateTime("created_at")));
		edited_at = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("edited_at")) ? null : new DateTime?(data.GetDateTime("edited_at")));
		address = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("address")) ? null : data.GetString("address"));
		created_by = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("created_by")) ? null : data.GetString("created_by"));
		edited_by = (((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("edited_by")) ? null : data.GetString("edited_by"));
	}

	public static List<VitriotoLocation> GetListByUsername(string username)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected O, but got Unknown
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Expected O, but got Unknown
		List<string> usernames = (from u in VitriotoUser.GetChildUser(username)
			select u.username).Append(username).Distinct().ToList();
		string queryUsernames = string.Join("','", usernames);
		List<VitriotoLocation> list = new List<VitriotoLocation>();
		MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)conn).Open();
			MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_locations WHERE username IN (@username)", conn);
			try
			{
				cmd.Parameters.AddWithValue("@username", (object)queryUsernames);
				MySqlDataReader reader = cmd.ExecuteReader();
				try
				{
					while (((DbDataReader)(object)reader).Read())
					{
						list.Add(new VitriotoLocation(reader));
					}
					return list;
				}
				finally
				{
					((IDisposable)reader)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)cmd)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)conn)?.Dispose();
		}
	}

	public static List<VitriotoLocation> GetAll()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		List<VitriotoLocation> list = new List<VitriotoLocation>();
		MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)conn).Open();
			MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_locations", conn);
			try
			{
				MySqlDataReader reader = cmd.ExecuteReader();
				try
				{
					while (((DbDataReader)(object)reader).Read())
					{
						list.Add(new VitriotoLocation(reader));
					}
					return list;
				}
				finally
				{
					((IDisposable)reader)?.Dispose();
				}
			}
			finally
			{
				((IDisposable)cmd)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)conn)?.Dispose();
		}
	}
}
