using System.Globalization;

namespace VNET_AT_Backend.TransferModule.C08;

public class C08VehicleMessage
{
	public string license_plate { get; set; } = string.Empty;


	public C08BusinessType? business_type { get; set; }

	public string driver_license_number { get; set; } = string.Empty;


	public string tax_code { get; set; } = string.Empty;


	public string compliance_device_number { get; set; } = string.Empty;


	public string compliance_device_type { get; set; } = string.Empty;


	public string device_id { get; set; } = string.Empty;


	public string sim_number { get; set; } = string.Empty;


	public string installation_date { get; set; } = "null";


	public string chassis_number { get; set; } = string.Empty;


	public double load_capacity { get; set; }

	public long update_time { get; set; }

	public int message_type { get; set; } = 1;


	public string provider_id { get; set; } = string.Empty;


	public override string ToString()
	{
		string businessTypeStr = (business_type.HasValue ? ((int)business_type.Value).ToString() : "null");
		return $"{C08EnumHelper.NullOrValue(license_plate)}|{businessTypeStr}|{C08EnumHelper.NullOrValue(driver_license_number)}|{C08EnumHelper.NullOrValue(tax_code)}|{C08EnumHelper.NullOrValue(compliance_device_number)}|{C08EnumHelper.NullOrValue(compliance_device_type)}|{C08EnumHelper.NullOrValue(device_id)}|{C08EnumHelper.NullOrValue(sim_number)}|{installation_date}|{C08EnumHelper.NullOrValue(chassis_number)}|{load_capacity.ToString(CultureInfo.InvariantCulture)}|{update_time}|{message_type}|{provider_id}";
	}
}
