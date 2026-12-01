namespace VNET_AT_Backend.Processors.Aithings;

public abstract class AithingsPackage
{
	public string imei { get; set; } = string.Empty;


	public string timestamp { get; set; } = string.Empty;


	public Constants.AithingsPackageType package_type { get; set; }

	public int? storage_id { get; set; }

	public bool? is_history { get; set; }

	public AithingsPackage()
	{
	}
}
