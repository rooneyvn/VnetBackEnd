using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using Npgsql;

namespace VNET_REPORT_APIS.Dao;

public class PostgisCommon
{
	public static string TakeAddressViaPostgis(double latitude, double longitude)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Expected O, but got Unknown
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		string cmd = string.Format("select type_4,name_4,name_3,name_2,(select tenduong from giaothong m where ST_expand(ST_GeometryFromText('POINT({0} {1})',4326), 0.0005) && m.geom and tenduong!='' and ST_Distance(ST_GeometryFromText('POINT({0} {1})',4326),m.geom)<0.0008 ORDER BY ST_Distance(ST_GeometryFromText('POINT({0} {1})',4326), m.geom) asc LIMIT 1) as tenduong from hanhchinhxa a where ST_expand(ST_GeometryFromText('POINT({0} {1})',4326), 0.0001) && a.geom and ST_Within(ST_GeometryFromText('POINT({0} {1})',4326),a.geom)=true LIMIT 1;", longitude.ToString("G", CultureInfo.InvariantCulture), latitude.ToString("G", CultureInfo.InvariantCulture));
		NpgsqlConnection connection = new NpgsqlConnection(Program.POSTGIS_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			NpgsqlDataReader data = new NpgsqlCommand(cmd, connection).ExecuteReader(CommandBehavior.Default);
			try
			{
				if (((DbDataReader)(object)data).Read())
				{
					List<string> addresses = new List<string>();
					string loaixa = (((DbDataReader)(object)data).IsDBNull("type_4") ? string.Empty : ((DbDataReader)(object)data).GetString("type_4"));
					string tenxa = (((DbDataReader)(object)data).IsDBNull("name_4") ? string.Empty : ((DbDataReader)(object)data).GetString("name_4"));
					string tenhuyen = (((DbDataReader)(object)data).IsDBNull("name_3") ? string.Empty : ((DbDataReader)(object)data).GetString("name_3"));
					string tentinh = (((DbDataReader)(object)data).IsDBNull("name_2") ? string.Empty : ((DbDataReader)(object)data).GetString("name_2"));
					string tenduong = (((DbDataReader)(object)data).IsDBNull("tenduong") ? string.Empty : ((DbDataReader)(object)data).GetString("tenduong"));
					if (!string.IsNullOrEmpty(tenduong))
					{
						addresses.Add("Đường " + tenduong);
					}
					if (!string.IsNullOrEmpty(loaixa) && !string.IsNullOrEmpty(tenxa))
					{
						addresses.Add(loaixa + " " + tenxa);
					}
					if (!string.IsNullOrEmpty(tenhuyen))
					{
						addresses.Add(tenhuyen);
					}
					if (!string.IsNullOrEmpty(tentinh))
					{
						addresses.Add(tentinh);
					}
					return string.Join(", ", addresses);
				}
			}
			finally
			{
				((IDisposable)data)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)connection)?.Dispose();
		}
		return string.Empty;
	}

	public static string TakeRoadNameViaPostgis(double latitude, double longitude)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		NpgsqlConnection con = new NpgsqlConnection(Program.POSTGIS_CONNECTION_STRING);
		try
		{
			NpgsqlCommand cmd = new NpgsqlCommand("\r\n                SELECT tenduong \r\n                FROM giaothong m\r\n                WHERE \r\n                    m.tenduong <> '' \r\n                    AND ST_DWithin(\r\n                            m.geom,\r\n                            ST_SetSRID(ST_MakePoint(@lon, @lat), 4326),\r\n                            0.0008\r\n                        )\r\n                ORDER BY \r\n                    ST_Distance(\r\n                        m.geom,\r\n                        ST_SetSRID(ST_MakePoint(@lon, @lat), 4326)\r\n                    )\r\n                LIMIT 1;\r\n            ", con);
			try
			{
				cmd.Parameters.AddWithValue("lat", (object)latitude);
				cmd.Parameters.AddWithValue("lon", (object)longitude);
				((DbConnection)(object)con).Open();
				NpgsqlDataReader reader = cmd.ExecuteReader(CommandBehavior.Default);
				try
				{
					if (((DbDataReader)(object)reader).Read())
					{
						return ((DbDataReader)(object)reader).IsDBNull(((DbDataReader)(object)reader).GetOrdinal("tenduong")) ? string.Empty : ((DbDataReader)(object)reader).GetString(((DbDataReader)(object)reader).GetOrdinal("tenduong"));
					}
					return string.Empty;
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
			((IDisposable)con)?.Dispose();
		}
	}
}
