using System;
using System.Data;
using System.Data.Common;
using MySqlConnector;

namespace VNET_REPORT_APIS.Models;

public class DriverLoginHistory
{
	public long Id { get; set; }

	public string DriverName { get; set; }

	public string LicensePlate { get; set; } = string.Empty;


	public int ActionType { get; set; }

	public string DriverLicenseNumber { get; set; }

	public long WorkTime { get; set; }

	public bool Valid { get; set; } = true;


	public DriverLoginHistory(MySqlDataReader data)
	{
		try
		{
			Id = Convert.ToInt64(((DbDataReader)(object)data)["id"]);
			DriverName = (((DbDataReader)(object)data).IsDBNull("driver_name") ? string.Empty : data.GetString("driver_name").Trim());
			LicensePlate = (((DbDataReader)(object)data).IsDBNull("vehicle_plate") ? string.Empty : data.GetString("vehicle_plate").Trim());
			DriverLicenseNumber = (((DbDataReader)(object)data).IsDBNull("license_number") ? string.Empty : data.GetString("license_number").Trim());
			ActionType = Convert.ToInt32(((DbDataReader)(object)data)["action_type"]);
			WorkTime = Convert.ToInt64(((DbDataReader)(object)data)["worktime_timestamp"]);
		}
		catch (Exception ex)
		{
			Program.WriteError("Parse DeviceInfo error with message: " + ex.Message);
			Valid = false;
		}
	}
}
