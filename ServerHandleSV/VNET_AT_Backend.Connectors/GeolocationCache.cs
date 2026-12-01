using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using MySqlConnector;
using VNET_AT_Backend.Models.Others;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Connectors;

public class GeolocationCache
{
	public long Id { get; set; }

	public string CacheType { get; set; } = string.Empty;


	public string CacheKey { get; set; } = string.Empty;


	public string InputData { get; set; } = string.Empty;


	public double Latitude { get; set; }

	public double Longitude { get; set; }

	public double Accuracy { get; set; }

	public int HitCount { get; set; }

	public DateTime CreatedAt { get; set; }

	public DateTime UpdatedAt { get; set; }

	public GeolocationCache()
	{
	}

	public GeolocationCache(MySqlDataReader reader)
	{
		Id = reader.GetInt64("id");
		CacheType = reader.GetString("cache_type");
		CacheKey = reader.GetString("cache_key");
		InputData = (reader.IsDBNull("input_data") ? string.Empty : reader.GetString("input_data"));
		Latitude = reader.GetDouble("latitude");
		Longitude = reader.GetDouble("longitude");
		Accuracy = reader.GetDouble("accuracy");
		HitCount = reader.GetInt32("hit_count");
		CreatedAt = reader.GetDateTime("created_at");
		UpdatedAt = reader.GetDateTime("updated_at");
	}

	public static string GenerateWiFiCacheKey(List<WiFiAP> wifiList)
	{
		if (wifiList == null || wifiList.Count == 0)
		{
			return string.Empty;
		}
		List<string> sortedMacs = (from w in wifiList
			select w.MacAddress.ToUpper() into m
			orderby m
			select m).ToList();
		string combined = string.Join("|", sortedMacs);
		return MF.ComputeMD5Hash(combined);
	}

	public static string GenerateLBSCacheKey(LBS lbs)
	{
		if (lbs == null || lbs.net_cellid == 0)
		{
			return string.Empty;
		}
		string combined = $"{lbs.net_mcc}|{lbs.net_mnc}|{lbs.net_lac}|{lbs.net_cellid}";
		return MF.ComputeMD5Hash(combined);
	}

	public static string GenerateCombinedCacheKey(List<WiFiAP>? wifiList, LBS? lbs)
	{
		List<string> parts = new List<string>();
		if (wifiList != null && wifiList.Count > 0)
		{
			IOrderedEnumerable<string> sortedMacs = from w in wifiList
				select w.MacAddress.ToUpper() into m
				orderby m
				select m;
			parts.Add("W:" + string.Join(",", sortedMacs));
		}
		if (lbs != null && lbs.net_cellid != 0)
		{
			parts.Add($"L:{lbs.net_mcc}|{lbs.net_mnc}|{lbs.net_lac}|{lbs.net_cellid}");
		}
		if (parts.Count == 0)
		{
			return string.Empty;
		}
		string combined = string.Join("|", parts);
		return MF.ComputeMD5Hash(combined);
	}

	public override string ToString()
	{
		return $"[{CacheType}] Lat={Latitude:F6}, Lon={Longitude:F6}, Accuracy={Accuracy:F1}m, Hits={HitCount}";
	}
}
