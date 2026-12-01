namespace VNET_AT_Backend.Models.Others;

public class LBS
{
	public int net_mcc { get; set; }

	public int net_mnc { get; set; }

	public int net_lac { get; set; }

	public int net_cellid { get; set; }

	public int reserved { get; set; }

	public int signal { get; set; }

	public override string ToString()
	{
		return $"MCC:{net_mcc}, MNC:{net_mnc}, LAC:{net_lac}, CellID:{net_cellid}, Signal:{signal}";
	}

	public LBS Clone()
	{
		return (LBS)MemberwiseClone();
	}
}
