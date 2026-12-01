using NetTopologySuite.Geometries;

namespace VNET_ADDRESS_LOOKUP.Models;

public class CommuneInfo
{
	public string Name { get; set; }

	public Geometry Geometry { get; set; }
}
