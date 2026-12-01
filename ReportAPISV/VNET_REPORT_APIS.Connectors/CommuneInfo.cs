using NetTopologySuite.Geometries;

namespace VNET_REPORT_APIS.Connectors;

public class CommuneInfo
{
	public string Name { get; set; }

	public Geometry Geometry { get; set; }
}
