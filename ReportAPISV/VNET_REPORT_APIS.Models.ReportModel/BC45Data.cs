using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC45Data : ReportDataModelAbstract
{
	public string LicensePlate { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string DateData { get; set; }

	public DateTime TimeStart { get; set; }

	public DateTime TimeEnd { get; set; }

	public long TotalTimeDriving { get; set; }

	public long TotalTimeRemaining { get; set; }

	public string CoordinateStart { get; set; }

	public string CoordinateEnd { get; set; }

	public string AddressStart { get; set; }

	public string AddressEnd { get; set; }

	public double TotalDistance { get; set; }

	public BC45Data(string date, DeviceInfo device, List<ZData> zdatas, List<string> drivers, List<VitriotoLocation> locations)
	{
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			setValid(valid: true);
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
			TimeStart = first.timestamp;
			TimeEnd = last.timestamp;
			TotalTimeDriving = last.timestamp_utc - first.timestamp_utc;
			CoordinateStart = first.latitude + "," + first.longitude;
			CoordinateEnd = last.latitude + "," + last.longitude;
			AddressStart = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			AddressEnd = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			TotalDistance = MF.CalcTotalDistance(zdatas, device.ParamDistance);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC45DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
