using System;
using System.Collections.Generic;
using VNET_REPORT_APIS.Models.DeviceData;

namespace VNET_REPORT_APIS.Utils;

public class GeoLocationUtils
{
	private const double EarthRadius = 6371000.0;

	public static bool isInCircle(double centerLat, double centerLng, double pointLat, double pointLng, double radius)
	{
		double distance = calcDistanceInMeters(centerLat, centerLng, pointLat, pointLng);
		return distance <= radius;
	}

	public static double calcDistanceInMeters(double lat1, double lng1, double lat2, double lng2)
	{
		double dLat = ToRadians(lat2 - lat1);
		double dLon = ToRadians(lng2 - lng1);
		lat1 = ToRadians(lat1);
		lat2 = ToRadians(lat2);
		double a = Math.Pow(Math.Sin(dLat / 2.0), 2.0) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(dLon / 2.0), 2.0);
		double c = 2.0 * Math.Asin(Math.Sqrt(a));
		return 6371000.0 * c;
	}

	private static double ToRadians(double angle)
	{
		return Math.PI * angle / 180.0;
	}

	public static bool isInPolygon(double pointLat, double pointLng, List<Point> points)
	{
		if (points == null || points.Count < 3)
		{
			return false;
		}
		bool inside = false;
		int count = points.Count;
		int i = 0;
		int j = count - 1;
		while (i < count)
		{
			Point pi = points[i];
			Point pj = points[j];
			if (pi.Lat > pointLat != pj.Lat > pointLat && pointLng < (pj.Lng - pi.Lng) * (pointLat - pi.Lat) / (pj.Lat - pi.Lat) + pi.Lng)
			{
				inside = !inside;
			}
			j = i++;
		}
		return inside;
	}
}
