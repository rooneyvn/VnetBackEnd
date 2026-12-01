namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackLoginData
{
	public string imei { get; set; } = string.Empty;


	public string model_code { get; set; } = string.Empty;


	public ushort timezone_raw { get; set; }

	public double timezone_hours { get; set; }

	public bool is_chinese { get; set; }

	public bool is_english { get; set; }
}
