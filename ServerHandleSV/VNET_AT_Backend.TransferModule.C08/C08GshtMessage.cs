using System.Globalization;

namespace VNET_AT_Backend.TransferModule.C08;

public class C08GshtMessage
{
	public string license_plate { get; set; } = string.Empty;


	public long timestamp { get; set; }

	public double speed { get; set; }

	public string location { get; set; } = string.Empty;


	public string driver_license_number { get; set; } = string.Empty;


	public string tax_code { get; set; } = string.Empty;


	public string provider_id { get; set; } = string.Empty;


	public string? transport_business_unit { get; set; }

	public int? passenger_capacity { get; set; }

	public double? vehicle_load { get; set; }

	public C08BusinessType? business_type { get; set; }

	public override string ToString()
	{
		return $"{C08EnumHelper.NullOrValue(license_plate)}|{timestamp}|{speed.ToString(CultureInfo.InvariantCulture)}|{C08EnumHelper.NullOrValue(location)}|{C08EnumHelper.NullOrValue(driver_license_number)}|{C08EnumHelper.NullOrValue(tax_code)}|{provider_id}|{C08EnumHelper.NullOrValue(transport_business_unit)}|{(passenger_capacity.HasValue ? passenger_capacity.Value.ToString() : "null")}|{(vehicle_load.HasValue ? vehicle_load.Value.ToString(CultureInfo.InvariantCulture) : "null")}|{(business_type.HasValue ? ((int)business_type.Value).ToString() : "null")}";
	}
}
