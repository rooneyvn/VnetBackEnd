using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC21DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string LicensePlateNumber { get; set; }

	public string TimeStart { get; set; }

	public string AddressStart { get; set; }

	public string TimeEnd { get; set; }

	public string AddressEnd { get; set; }

	public TimeSpan TimeDuration { get; set; }

	public double TotalDistance { get; set; }

	public string RouterLink { get; set; } = string.Empty;


	public string Notes { get; set; } = string.Empty;


	public BC21DataModel(DeviceInfo device, List<List<ZData>> listZdatas, int number, bool isOver10h, List<VitriotoLocation> locations)
	{
		if (listZdatas.Count < 1)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			No = number;
			ZData first = listZdatas.First().First();
			ZData last = listZdatas.Last().Last();
			if (device != null)
			{
				LicensePlateNumber = device.NumberPlate;
			}
			dynamic obj = ((first.driver_info == null) ? null : JsonConvert.DeserializeObject<object>(first.driver_info));
			if (obj != null && obj.Name != null)
			{
				DriverName = (string)obj.Name;
			}
			if (obj != null && obj.License != null)
			{
				DriverLicenseNumber = (string)obj.License;
			}
			TimeStart = first.timestamp.ToString("yyyy-MM-dd HH:mm:ss");
			AddressStart = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			TimeEnd = last.timestamp.ToString("yyyy-MM-dd HH:mm:ss");
			AddressEnd = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			foreach (List<ZData> zdatas in listZdatas)
			{
				TotalDistance += MF.CalcTotalDistance(zdatas, device.ParamDistance);
				TimeDuration += zdatas.Last().timestamp - zdatas.First().timestamp;
			}
			if (isOver10h && TimeDuration < TimeSpan.FromHours(10.0))
			{
				setValid(valid: false);
			}
		}
		catch (Exception ex)
		{
			Program.WriteError(("new BC21DataModel() for deviceId " + device != null) ? device.Id.ToString() : (listZdatas.First().First().driver_code + " error " + ex.Message));
			setValid(valid: false);
		}
	}
}
