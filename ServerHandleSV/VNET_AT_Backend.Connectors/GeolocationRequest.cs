using System.Collections.Generic;

namespace VNET_AT_Backend.Connectors;

public class GeolocationRequest
{
	public bool considerIp { get; set; }

	public List<CellTowerRequest>? cellTowers { get; set; }

	public List<WiFiAccessPointRequest>? wifiAccessPoints { get; set; }
}
