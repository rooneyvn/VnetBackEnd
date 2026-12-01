using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC44Data : ReportDataModelAbstract
{
	public string DriverName { get; set; } = string.Empty;


	public string DriverLicenseNumber { get; set; } = string.Empty;


	public string LicensePlate { get; set; } = string.Empty;


	public string DateData { get; set; }

	public string TimeStart { get; set; }

	public string TimeEnd { get; set; }

	public long TotalTimeDriving { get; set; }

	public long TotalTimeRemaining { get; set; }

	public string CoordinateStart { get; set; }

	public string CoordinateEnd { get; set; }

	public string AddressStart { get; set; }

	public string AddressEnd { get; set; }

	public BC44Data(string date, DeviceInfo device, List<ZData> zdatas, List<string> drivers, List<VitriotoLocation> locations)
	{
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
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
			else
			{
				DriverLicenseNumber = "Lái xe đăng xuất";
			}
			DateData = date;
			TimeStart = first.timestamp.ToString("HH:mm:ss dd/MM/yyyy");
			TimeEnd = last.timestamp.ToString("HH:mm:ss dd/MM/yyyy");
			TotalTimeRemaining = Constants.TIME_DRIVING_10H - TotalTimeDriving;
			TotalTimeDriving = last.timestamp_utc - first.timestamp_utc;
			CoordinateStart = first.latitude + "," + first.longitude;
			CoordinateEnd = last.latitude + "," + last.longitude;
			AddressStart = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			AddressEnd = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC44DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
