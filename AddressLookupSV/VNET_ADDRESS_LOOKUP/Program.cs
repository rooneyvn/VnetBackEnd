using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using VNET_ADDRESS_LOOKUP.Models;

namespace VNET_ADDRESS_LOOKUP;

public class Program
{
	// Cache địa chỉ theo ô tọa độ làm tròn 4 chữ số (~11m). ConcurrentDictionary vì nhiều request ghi đồng thời.
	public static ConcurrentDictionary<(double Lat, double Lon), string> geo_cache { get; } = new ConcurrentDictionary<(double Lat, double Lon), string>();

	// Số phần tử tối đa của cache; vượt quá thì xóa toàn bộ để tránh tăng RAM vô hạn.
	public static int MaxCacheEntries { get; set; } = 500000;

	// Có thể null nếu không nạp được file GeoJSON — nơi dùng phải kiểm tra.
	public static CommuneLocator _communeLocator { get; set; }

	// Đọc từ cấu hình ConnectionStrings:PostGIS (appsettings.json hoặc biến môi trường ConnectionStrings__PostGIS).
	public static string POSTGIS_CONNECTION_STRING { get; set; }

	public static int Main(string[] args)
	{
		Console.OutputEncoding = System.Text.Encoding.UTF8;
		IHost host = CreateHostBuilder(args).Build();
		IConfiguration config = host.Services.GetRequiredService<IConfiguration>();

		POSTGIS_CONNECTION_STRING = config.GetConnectionString("PostGIS");
		if (string.IsNullOrWhiteSpace(POSTGIS_CONNECTION_STRING))
		{
			PrintError("Thiếu cấu hình ConnectionStrings:PostGIS (appsettings.json hoặc biến môi trường ConnectionStrings__PostGIS).");
			return 1;
		}
		MaxCacheEntries = config.GetValue("AddressLookup:MaxCacheEntries", 500000);

		string geoJsonPath = ResolveDataPath(config.GetValue("AddressLookup:CommuneGeoJsonPath", "Data/vn_communes.geojson"));
		try
		{
			_communeLocator = new CommuneLocator(geoJsonPath);
		}
		catch (Exception ex)
		{
			PrintError("Không nạp được CommuneLocator từ '" + geoJsonPath + "': " + ex.Message + " — sẽ chỉ dùng tra cứu PostGIS (hanhchinhxa).");
		}

		try
		{
			double lat = 21.0278;
			double lon = 105.8342;
			string roadName = TakeRoadNameViaPostgis(lat, lon);
			string commune = _communeLocator?.FindCommune(lat, lon) ?? string.Empty;
			PrintLog($"Test Address Lookup for ({lat}, {lon}): Đường {roadName}, {commune}", ConsoleColor.Green);
		}
		catch (Exception ex)
		{
			PrintError("Self-test tra địa chỉ thất bại (kiểm tra kết nối PostGIS): " + ex.Message);
		}

		host.Run();
		return 0;
	}

	// Đường dẫn tương đối: ưu tiên theo thư mục làm việc (giữ hành vi cũ), nếu không có thì thử theo thư mục chứa DLL.
	private static string ResolveDataPath(string path)
	{
		if (Path.IsPathRooted(path) || File.Exists(path))
		{
			return path;
		}
		string besideDll = Path.Combine(AppContext.BaseDirectory, path);
		return File.Exists(besideDll) ? besideDll : path;
	}

	public static void AddToCache((double Lat, double Lon) key, string address)
	{
		// Không cache kết quả rỗng để lỗi tạm thời (DB chập chờn) không bị "đóng băng".
		if (string.IsNullOrEmpty(address))
		{
			return;
		}
		if (geo_cache.Count >= MaxCacheEntries)
		{
			geo_cache.Clear();
		}
		geo_cache[key] = address;
	}

	public static IHostBuilder CreateHostBuilder(string[] args)
	{
		return Host.CreateDefaultBuilder(args).ConfigureWebHostDefaults(delegate(IWebHostBuilder webBuilder)
		{
			webBuilder.UseStartup<Startup>().UseUrls("http://0.0.0.0:9999/");
		});
	}

	public static string TakeRoadNameViaPostgisOld(double latitude, double longitude)
	{
		string cmd = string.Format("SELECT tenduong FROM giaothong m WHERE ST_expand(ST_GeometryFromText('POINT({0} {1})',4326), 0.0005) && m.geom AND tenduong!='' AND ST_Distance(ST_GeometryFromText('POINT({0} {1})',4326),m.geom)<0.0008 ORDER BY ST_Distance(ST_GeometryFromText('POINT({0} {1})',4326), m.geom) ASC LIMIT 1;", longitude.ToString("G", CultureInfo.InvariantCulture), latitude.ToString("G", CultureInfo.InvariantCulture));
		using (NpgsqlConnection connection = new NpgsqlConnection(POSTGIS_CONNECTION_STRING))
		{
			connection.Open();
			using NpgsqlDataReader data = new NpgsqlCommand(cmd, connection).ExecuteReader();
			if (data.Read())
			{
				return data.IsDBNull("tenduong") ? string.Empty : data.GetString("tenduong");
			}
		}
		return string.Empty;
	}

	public static string TakeRoadNameViaPostgis(double latitude, double longitude)
	{
		using NpgsqlConnection con = new NpgsqlConnection(POSTGIS_CONNECTION_STRING);
		using NpgsqlCommand cmd = new NpgsqlCommand("\r\n                SELECT tenduong \r\n                FROM giaothong m\r\n                WHERE \r\n                    m.tenduong <> '' \r\n                    AND ST_DWithin(\r\n                            m.geom,\r\n                            ST_SetSRID(ST_MakePoint(@lon, @lat), 4326),\r\n                            0.0008\r\n                        )\r\n                ORDER BY \r\n                    ST_Distance(\r\n                        m.geom,\r\n                        ST_SetSRID(ST_MakePoint(@lon, @lat), 4326)\r\n                    )\r\n                LIMIT 1;\r\n            ", con);
		cmd.Parameters.AddWithValue("lat", latitude);
		cmd.Parameters.AddWithValue("lon", longitude);
		con.Open();
		using NpgsqlDataReader reader = cmd.ExecuteReader();
		if (reader.Read())
		{
			return reader.IsDBNull(reader.GetOrdinal("tenduong")) ? string.Empty : reader.GetString(reader.GetOrdinal("tenduong"));
		}
		return string.Empty;
	}

	public static string TakeAddressViaPostgis(double latitude, double longitude)
	{
		string cmd = string.Format("select type_4,name_4,name_3,name_2,(select tenduong from giaothong m where ST_expand(ST_GeometryFromText('POINT({0} {1})',4326), 0.0005) && m.geom and tenduong!='' and ST_Distance(ST_GeometryFromText('POINT({0} {1})',4326),m.geom)<0.0008 ORDER BY ST_Distance(ST_GeometryFromText('POINT({0} {1})',4326), m.geom) asc LIMIT 1) as tenduong from hanhchinhxa a where ST_expand(ST_GeometryFromText('POINT({0} {1})',4326), 0.0001) && a.geom and ST_Within(ST_GeometryFromText('POINT({0} {1})',4326),a.geom)=true LIMIT 1;", longitude.ToString("G", CultureInfo.InvariantCulture), latitude.ToString("G", CultureInfo.InvariantCulture));
		using (NpgsqlConnection connection = new NpgsqlConnection(POSTGIS_CONNECTION_STRING))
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

	public static void PrintLog(string content, ConsoleColor consoleColor = ConsoleColor.White)
	{
		if (consoleColor != ConsoleColor.White)
		{
			Console.ForegroundColor = consoleColor;
		}
		Console.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
		if (consoleColor != ConsoleColor.White)
		{
			Console.ForegroundColor = ConsoleColor.White;
		}
	}

	public static void PrintError(string content)
	{
		Console.ForegroundColor = ConsoleColor.Red;
		Console.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
		Console.ForegroundColor = ConsoleColor.White;
	}
}
