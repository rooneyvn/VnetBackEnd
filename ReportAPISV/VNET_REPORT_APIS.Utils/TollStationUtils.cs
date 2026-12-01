using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.DeviceData;

namespace VNET_REPORT_APIS.Utils;

public class TollStationUtils
{
	private const double EarthRadius = 6371000.0;

	public static TollStation? isInTollStation(ZData zdata, List<TollStation> tollStationIns)
	{
		foreach (TollStation tollStation in tollStationIns)
		{
			if ("circle" == tollStation.StationZoneShape)
			{
				if (isInCircle(zdata, tollStation))
				{
					return tollStation;
				}
			}
			else if ("polygon" == tollStation.StationZoneShape && isInPolygon(zdata, tollStation))
			{
				return tollStation;
			}
		}
		return null;
	}

	public static List<TollStation>? IsListInTollStation(ZData zdata, List<TollStation> tollStations)
	{
		if (tollStations == null || tollStations.Count == 0)
		{
			return null;
		}
		List<TollStation> result = new List<TollStation>();
		foreach (TollStation tollStation in tollStations)
		{
			bool isIn = false;
			if (tollStation.StationZoneShape == "circle")
			{
				isIn = isInCircle(zdata, tollStation);
			}
			else if (tollStation.StationZoneShape == "polygon")
			{
				isIn = isInPolygon(zdata, tollStation);
			}
			if (isIn)
			{
				result.Add(tollStation);
			}
		}
		if (result.Count <= 0)
		{
			return null;
		}
		return result;
	}

	private static bool isInCircle(ZData zdata, TollStation tollStation)
	{
		if (tollStation.Points == null || tollStation.Points.Count == 0)
		{
			return false;
		}
		Point center = tollStation.Points[0];
		double distance = calcDistanceInMeters(zdata.latitude, zdata.longitude, center.Lat, center.Lng);
		return distance <= tollStation.Radius;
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

	public static bool isInPolygon(ZData zdata, TollStation tollStation)
	{
		if (tollStation.Points == null || tollStation.Points.Count < 3)
		{
			return false;
		}
		bool inside = false;
		int count = tollStation.Points.Count;
		int i = 0;
		int j = count - 1;
		while (i < count)
		{
			Point pi = tollStation.Points[i];
			Point pj = tollStation.Points[j];
			if (pi.Lat > zdata.latitude != pj.Lat > zdata.latitude && zdata.longitude < (pj.Lng - pi.Lng) * (zdata.latitude - pi.Lat) / (pj.Lat - pi.Lat) + pi.Lng)
			{
				inside = !inside;
			}
			j = i++;
		}
		return inside;
	}

	public static int? getTollPrice(int type, List<TollPrice> tollPrices)
	{
		if (tollPrices == null || tollPrices.Count == 0)
		{
			return null;
		}
		return tollPrices.FirstOrDefault((TollPrice tp) => tp.TollStationType == type)?.Price;
	}

	public static double CalculateBearing(double lat1, double lon1, double lat2, double lon2)
	{
		double phi1 = DegreesToRadians(lat1);
		double phi2 = DegreesToRadians(lat2);
		double lamda = DegreesToRadians(lon2 - lon1);
		double y = Math.Sin(lamda) * Math.Cos(phi2);
		double x = Math.Cos(phi1) * Math.Sin(phi2) - Math.Sin(phi1) * Math.Cos(phi2) * Math.Cos(lamda);
		double atan = Math.Atan2(y, x);
		return (RadiansToDegrees(atan) + 360.0) % 360.0;
	}

	public static double CalculateBearing(TollStation tollStationIn, TollStation tollStationOut)
	{
		double lat1 = tollStationIn.Points[0].Lat;
		double lon1 = tollStationIn.Points[0].Lng;
		double lat2 = tollStationOut.Points[0].Lat;
		double lon2 = tollStationOut.Points[0].Lng;
		double phi1 = DegreesToRadians(lat1);
		double phi2 = DegreesToRadians(lat2);
		double lamda = DegreesToRadians(lon2 - lon1);
		double y = Math.Sin(lamda) * Math.Cos(phi2);
		double x = Math.Cos(phi1) * Math.Sin(phi2) - Math.Sin(phi1) * Math.Cos(phi2) * Math.Cos(lamda);
		double atan = Math.Atan2(y, x);
		return (RadiansToDegrees(atan) + 360.0) % 360.0;
	}

	private static double DegreesToRadians(double deg)
	{
		return deg * Math.PI / 180.0;
	}

	private static double RadiansToDegrees(double rad)
	{
		return rad * 180.0 / Math.PI;
	}

	public static bool IsSameDirection(double bearingAB, double bearingCD, double toleranceDegrees = 70.0)
	{
		double diff = Math.Abs(bearingAB - bearingCD);
		if (diff > 180.0)
		{
			diff = 360.0 - diff;
		}
		return diff <= toleranceDegrees;
	}

	public static bool IsOppositeDirection(double bearingAB, double bearingCD, double toleranceDegrees = 70.0)
	{
		double oppositeBearing = (bearingAB + 180.0) % 360.0;
		double diff = Math.Abs(oppositeBearing - bearingCD);
		if (diff > 180.0)
		{
			diff = 360.0 - diff;
		}
		return diff <= toleranceDegrees;
	}
}
