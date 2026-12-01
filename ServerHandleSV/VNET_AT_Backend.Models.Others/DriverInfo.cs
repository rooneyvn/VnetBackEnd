namespace VNET_AT_Backend.Models.Others;

public class DriverInfo
{
	public string Name { get; set; } = string.Empty;


	public string License { get; set; } = string.Empty;


	public DriverInfo(string license, string name)
	{
		Name = name;
		License = license;
	}
}
