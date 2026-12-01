namespace VNET_AT_Backend.TransferModule.C08;

public class C08DriverMessage
{
	public string driver_license_number { get; set; } = string.Empty;


	public string full_name { get; set; } = string.Empty;


	public string issue_date { get; set; } = "null";


	public string expiry_date { get; set; } = "null";


	public string issue_place { get; set; } = "null";


	public string license_type { get; set; } = "null";


	public long update_time { get; set; }

	public int message_type { get; set; } = 1;


	public string provider_id { get; set; } = string.Empty;


	public override string ToString()
	{
		return $"{C08EnumHelper.NullOrValue(driver_license_number)}|{C08EnumHelper.NullOrValue(full_name)}|{issue_date}|{expiry_date}|{issue_place}|{license_type}|{update_time}|{message_type}|{provider_id}";
	}
}
