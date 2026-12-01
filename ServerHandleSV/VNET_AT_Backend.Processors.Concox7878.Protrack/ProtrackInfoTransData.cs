namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackInfoTransData
{
	public byte information_type { get; set; }

	public bool has_external_voltage { get; set; }

	public double external_voltage { get; set; }

	public string imei { get; set; } = string.Empty;


	public string imsi { get; set; } = string.Empty;


	public string iccid { get; set; } = string.Empty;


	public string raw_content_hex { get; set; } = string.Empty;

}
