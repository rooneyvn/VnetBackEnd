using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC40DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string DateViolation { get; set; }

	public string TimeStartViolation { get; set; }

	public string TimeEndViolation { get; set; }

	public TimeSpan TotalTime { get; set; } = TimeSpan.Zero;


	public string CoordinateStartViolation { get; set; }

	public string CoordinateEndViolation { get; set; }

	public string AddressStartViolation { get; set; }

	public string AddressEndViolation { get; set; }

	public double TotalDistance { get; set; }

	public string Note { get; set; } = string.Empty;


	public string RouterLink { get; set; } = string.Empty;


	public BC40DataModel(DeviceInfo device, List<List<ZData>> lstZdatas, int number, List<VitriotoLocation> locations)
	{
		if (lstZdatas.Count < 1)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			ZData first = lstZdatas.First().First();
			ZData last = lstZdatas.Last().Last();
			No = number;
			LicensePlate = device.NumberPlate;
			dynamic obj = ((first.driver_info == null) ? null : JsonConvert.DeserializeObject<object>(first.driver_info));
			if (obj != null && obj.Name != null)
			{
				DriverName = (string)obj.Name;
			}
			if (obj != null && obj.License != null)
			{
				DriverLicenseNumber = (string)obj.License;
			}
			DateViolation = first.timestamp.ToString("dd-MM-yyyy");
			TimeStartViolation = first.timestamp.ToString("HH:mm:ss");
			TimeEndViolation = last.timestamp.ToString("HH:mm:ss");
			CoordinateStartViolation = first.latitude + "," + first.longitude;
			CoordinateEndViolation = last.latitude + "," + last.longitude;
			AddressStartViolation = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			AddressEndViolation = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			foreach (List<ZData> item in lstZdatas)
			{
				TotalTime += item.Last().timestamp - item.First().timestamp;
				TotalDistance += MF.CalcTotalDistance(item, device.ParamDistance);
			}
			if (TotalTime < TimeSpan.FromSeconds(Constants.TIME_DRIVING_10H))
			{
				setValid(valid: false);
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC40DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
