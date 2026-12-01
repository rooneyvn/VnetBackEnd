using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.Index.Quadtree;
using NetTopologySuite.IO;

namespace VNET_REPORT_APIS.Connectors;

public class CommuneLocator
{
	private readonly Quadtree<CommuneInfo> _index = new Quadtree<CommuneInfo>();

	public CommuneLocator(string geoJsonPath)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected O, but got Unknown
		GeoJsonReader reader = new GeoJsonReader();
		FeatureCollection featureCollection = reader.Read<FeatureCollection>(File.ReadAllText(geoJsonPath));
		int count = ((Collection<IFeature>)(object)featureCollection).Count;
		foreach (IFeature feature in (Collection<IFeature>)(object)featureCollection)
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
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Expected O, but got Unknown
		Point point = new Point(lon, lat);
		Envelope env = ((Geometry)point).EnvelopeInternal;
		IList<CommuneInfo> candidates = _index.Query(env);
		foreach (CommuneInfo c in candidates)
		{
			if (c.Geometry.Contains((Geometry)(object)point))
			{
				return c.Name;
			}
		}
		return string.Empty;
	}
}
