using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Npgsql;

namespace VNET_AT_Backend.DAO;

public class PostgisCommon
{
	public static string TakeAddress(double latitude, double longitude)
	{
		string cmd = string.Format("select type_4,name_4,name_3,name_2,(select tenduong from giaothong m where ST_expand(ST_GeometryFromText('POINT({0} {1})',4326), 0.0005) && m.geom and tenduong!='' and ST_Distance(ST_GeometryFromText('POINT({0} {1})',4326),m.geom)<0.0008 ORDER BY ST_Distance(ST_GeometryFromText('POINT({0} {1})',4326), m.geom) asc LIMIT 1) as tenduong from hanhchinhxa a where ST_expand(ST_GeometryFromText('POINT({0} {1})',4326), 0.0001) && a.geom and ST_Within(ST_GeometryFromText('POINT({0} {1})',4326),a.geom)=true LIMIT 1;", longitude.ToString("G", CultureInfo.InvariantCulture), latitude.ToString("G", CultureInfo.InvariantCulture));
		using (NpgsqlConnection connection = new NpgsqlConnection(Program.POSTGIS_CONNECTION_STRING))
		{
			connection.Open();
			using NpgsqlDataReader data = new NpgsqlCommand(cmd, connection).ExecuteReader();
			if (data.Read())
			{
				List<string> addresses = new List<string>();
				string type_4 = (data.IsDBNull("type_4") ? string.Empty : data.GetString("type_4"));
				string name_4 = (data.IsDBNull("name_4") ? string.Empty : data.GetString("name_4"));
				string name_3 = (data.IsDBNull("name_3") ? string.Empty : data.GetString("name_3"));
				string name_2 = (data.IsDBNull("name_2") ? string.Empty : data.GetString("name_2"));
				string tenduong = (data.IsDBNull("tenduong") ? string.Empty : data.GetString("tenduong"));
				if (!string.IsNullOrEmpty(tenduong))
				{
					addresses.Add("Đường " + tenduong);
				}
				if (!string.IsNullOrEmpty(type_4) && !string.IsNullOrEmpty(name_4))
				{
					addresses.Add(type_4 + " " + name_4);
				}
				if (!string.IsNullOrEmpty(name_3))
				{
					addresses.Add(name_3);
				}
				if (!string.IsNullOrEmpty(name_2))
				{
					addresses.Add(name_2);
				}
				return string.Join(", ", addresses);
			}
		}
		return string.Empty;
	}
}
