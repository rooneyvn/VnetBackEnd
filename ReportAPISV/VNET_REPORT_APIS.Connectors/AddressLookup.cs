using System;
using System.Collections.Generic;
using System.Linq;
using NetTopologySuite.Geometries;
using VNET_REPORT_APIS.Dao;
using VNET_REPORT_APIS.Models;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Connectors;

public class AddressLookup
{
	public static CommuneLocator _communeLocator { get; set; }

	public static Dictionary<Tuple<double, double>, string> geo_cache { get; set; } = new Dictionary<Tuple<double, double>, string>();


	public static string TakeAddress(double latitude, double longitude, List<VitriotoLocation> locations)
	{
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Expected O, but got Unknown
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Expected O, but got Unknown
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Expected O, but got Unknown
		if (locations != null && locations.Count > 0)
		{
			foreach (VitriotoLocation loc in locations)
			{
				if (loc.points == null || loc.points.Count <= 0)
				{
					continue;
				}
				try
				{
					if (loc.type == "circle")
					{
						double centerLat = loc.points[0].lat;
						double centerLon = loc.points[0].lng;
						double rad = loc.radius.GetValueOrDefault();
						double distance = MF.CalcDistance(latitude, longitude, centerLat, centerLon);
						if (distance * 1000.0 <= rad)
						{
							return loc.name;
						}
					}
					else if (loc.type == "polygon")
					{
						Polygon polygon = new Polygon(new LinearRing(((IEnumerable<PointLocation>)loc.points).Select((Func<PointLocation, Coordinate>)((PointLocation p) => new Coordinate(p.lng, p.lat))).ToArray()));
						Point point = new Point(longitude, latitude);
						if (((Geometry)polygon).Contains((Geometry)(object)point))
						{
							return loc.name;
						}
					}
				}
				catch (Exception ex)
				{
					Program.PrintLog("Error in TakeAddress location check at loc " + loc.name + ": " + ex.Message, ConsoleColor.Red);
				}
			}
		}
		double roundedLat = Math.Round(latitude, 4);
		double roundedLon = Math.Round(longitude, 4);
		Tuple<double, double> key = new Tuple<double, double>(roundedLat, roundedLon);
		if (geo_cache.ContainsKey(key))
		{
			return geo_cache[key];
		}
		string roadName = PostgisCommon.TakeRoadNameViaPostgis(latitude, longitude);
		string commune = _communeLocator.FindCommune(latitude, longitude);
		string fullAddress = string.Empty;
		fullAddress = (string.IsNullOrEmpty(commune) ? PostgisCommon.TakeAddressViaPostgis(latitude, longitude) : ((!string.IsNullOrEmpty(roadName)) ? ("Đường " + roadName + ", " + commune) : commune));
		geo_cache[key] = fullAddress;
		return fullAddress;
	}

	public static (string address, bool from_cache) TakeAddressFull(double latitude, double longitude, List<VitriotoLocation> locations)
	{
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Expected O, but got Unknown
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Expected O, but got Unknown
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Expected O, but got Unknown
		if (locations != null && locations.Count > 0)
		{
			foreach (VitriotoLocation loc in locations)
			{
				if (loc.points == null || loc.points.Count <= 0)
				{
					continue;
				}
				if (loc.type == "circle")
				{
					double centerLat = loc.points[0].lat;
					double centerLon = loc.points[0].lng;
					double rad = loc.radius.GetValueOrDefault();
					double distance = MF.CalcDistance(latitude, longitude, centerLat, centerLon);
					if (distance * 1000.0 <= rad)
					{
						return (loc.name, false);
					}
				}
				else if (loc.type == "polygon")
				{
					Polygon polygon = new Polygon(new LinearRing(((IEnumerable<PointLocation>)loc.points).Select((Func<PointLocation, Coordinate>)((PointLocation p) => new Coordinate(p.lng, p.lat))).ToArray()));
					Point point = new Point(longitude, latitude);
					if (((Geometry)polygon).Contains((Geometry)(object)point))
					{
						return (loc.name, false);
					}
				}
			}
		}
		double roundedLat = Math.Round(latitude, 4);
		double roundedLon = Math.Round(longitude, 4);
		Tuple<double, double> key = new Tuple<double, double>(roundedLat, roundedLon);
		if (geo_cache.ContainsKey(key))
		{
			return (geo_cache[key], true);
		}
		string roadName = PostgisCommon.TakeRoadNameViaPostgis(latitude, longitude);
		string commune = _communeLocator.FindCommune(latitude, longitude);
		string fullAddress = string.Empty;
		fullAddress = (string.IsNullOrEmpty(commune) ? PostgisCommon.TakeAddressViaPostgis(latitude, longitude) : ((!string.IsNullOrEmpty(roadName)) ? ("Đường " + roadName + ", " + commune) : commune));
		return (fullAddress, false);
	}
}
