using System;
using System.Collections.Generic;
using System.IO;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.Index.Quadtree;
using NetTopologySuite.IO;

namespace VNET_ADDRESS_LOOKUP.Models;

public class CommuneLocator
{
	private readonly Quadtree<CommuneInfo> _index = new Quadtree<CommuneInfo>();

	public CommuneLocator(string geoJsonPath)
	{
		GeoJsonReader reader = new GeoJsonReader();
		FeatureCollection featureCollection = reader.Read<FeatureCollection>(File.ReadAllText(geoJsonPath));
		int count = featureCollection.Count;
		foreach (IFeature feature in featureCollection)
		{
			string loai = feature.Attributes["loai"]?.ToString() ?? "";
			string ten_xa = feature.Attributes["ten_xa"]?.ToString() ?? "";
			string ten_tinh = feature.Attributes["ten_tinh"]?.ToString() ?? "";
			if (!string.IsNullOrEmpty(loai) && !string.IsNullOrEmpty(ten_xa) && !string.IsNullOrEmpty(ten_tinh))
			{
				string address = $"{loai} {ten_xa}, {ten_tinh}";
				Geometry geometry = feature.Geometry;
				CommuneInfo commune = new CommuneInfo
				{
					Name = address,
					Geometry = geometry
				};
				Envelope env = geometry.EnvelopeInternal;
				_index.Insert(env, commune);
			}
		}
		Program.PrintLog("Loaded " + count + " commune features from " + geoJsonPath, ConsoleColor.Green);
	}

	public string FindCommune(double lat, double lon)
	{
		Point point = new Point(lon, lat);
		Envelope env = point.EnvelopeInternal;
		IList<CommuneInfo> candidates = _index.Query(env);
		foreach (CommuneInfo c in candidates)
		{
			if (c.Geometry.Contains(point))
			{
				return c.Name;
			}
		}
		return string.Empty;
	}
}
