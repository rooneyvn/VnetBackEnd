using System;
using VNET_REPORT_APIS.Models.DeviceData;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC12DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string Username { get; set; }

	public string DriverName { get; set; } = string.Empty;


	public string DriverLicenseNumber { get; set; } = string.Empty;


	public int ActionType { get; set; }

	public string DriverRfId { get; set; } = string.Empty;


	public string DeviceImei { get; set; } = string.Empty;


	public DateTime ActionTime { get; set; }

	public BC12DataModel(int no, DeviceInfo device, ZDriver history)
	{
		No = no;
		LicensePlate = device.NumberPlate;
		Username = device.User.UserName;
		DriverName = history.driver_name;
		DriverLicenseNumber = history.driver_license;
		ActionType = history.action_type;
		DriverRfId = history.driver_rfid;
		DeviceImei = device.IMEI;
		ActionTime = history.timestamp;
	}
}
