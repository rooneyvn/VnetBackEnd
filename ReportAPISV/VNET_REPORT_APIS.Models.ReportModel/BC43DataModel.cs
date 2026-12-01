using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC43DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensPlate { get; set; }

	public string DateData { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string TimeStart { get; set; }

	public string TimeEnd { get; set; }

	public string TotalTime { get; set; }

	public string CoordinateStart { get; set; }

	public string CoordinateEnd { get; set; }

	public string AddressStart { get; set; }

	public string AddressEnd { get; set; }

	public double TotalDistance { get; set; }

	public string RouterLink { get; set; } = string.Empty;


	public BC43DataModel(string date, DeviceInfo device, List<ZData> zdatas, int number, List<string> drivers, List<VitriotoLocation> locations)
	{
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		if (!drivers.Contains(zdatas.First().driver_code) && drivers.Count > 0)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			setValid(valid: true);
			No = number;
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
			LicensPlate = device.NumberPlate;
			DateData = date;
			TimeStart = first.timestamp.ToString("HH:mm:ss");
			TimeEnd = last.timestamp.ToString("HH:mm:ss");
			TotalTime = DateTimeUtils.SecondsToStringHHMMSS(last.timestamp_utc - first.timestamp_utc);
			CoordinateStart = first.latitude + "," + first.longitude;
			CoordinateEnd = last.latitude + "," + last.longitude;
			AddressStart = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			AddressEnd = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			TotalDistance = MF.CalcTotalDistance(zdatas, device.ParamDistance);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC43DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
