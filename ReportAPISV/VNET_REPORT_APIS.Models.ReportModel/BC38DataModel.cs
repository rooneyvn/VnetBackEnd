using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC38DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string DateViolation { get; set; }

	public string TimeStartViolation { get; set; }

	public string TimeEndViolation { get; set; }

	public string TotalTime { get; set; }

	public string CoordinateStartViolation { get; set; }

	public string CoordinateEndViolation { get; set; }

	public string AddressStartViolation { get; set; }

	public string AddressEndViolation { get; set; }

	public double TotalDistance { get; set; }

	public string Note { get; set; } = string.Empty;


	public string RouterLink { get; set; } = string.Empty;


	public BC38DataModel(DeviceInfo device, List<ZData> zdatas, int number, List<VitriotoLocation> locations)
	{
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			ZData last = zdatas.Last();
			ZData first = zdatas.First();
			No = number;
			LicensePlate = device.NumberPlate;
			dynamic obj = ((first.driver_info == null) ? null : JsonConvert.DeserializeObject<object>(first.driver_info));
			if (obj != null && obj.Name != null)
			{
				DriverName = (string)obj.Name;
			}
			else
			{
				DriverName = "Lái xe đăng xuất";
			}
			if (obj != null && obj.License != null)
			{
				DriverLicenseNumber = (string)obj.License;
			}
			DateViolation = zdatas.First().timestamp.ToString("dd-MM-yyyy");
			TimeStartViolation = zdatas.First().timestamp.ToString("HH:mm:ss");
			TimeEndViolation = zdatas.Last().timestamp.ToString("HH:mm:ss");
			TotalTime = DateTimeUtils.SecondsToStringHHMMSS(zdatas.Last().timestamp_utc - zdatas.First().timestamp_utc);
			CoordinateStartViolation = zdatas.First().latitude + "," + zdatas.First().longitude;
			CoordinateEndViolation = zdatas.Last().latitude + " " + zdatas.Last().longitude;
			AddressStartViolation = AddressLookup.TakeAddress(zdatas.First().latitude, zdatas.First().longitude, locations);
			AddressEndViolation = AddressLookup.TakeAddress(zdatas.Last().latitude, zdatas.Last().longitude, locations);
			TotalDistance = MF.CalcTotalDistance(zdatas, device.ParamDistance);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC38DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
