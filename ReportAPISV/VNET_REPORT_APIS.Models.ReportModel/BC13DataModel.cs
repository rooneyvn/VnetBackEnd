using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC13DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; } = string.Empty;


	public string TimeStart { get; set; }

	public string AddressStart { get; set; } = string.Empty;


	public string TimeEnd { get; set; }

	public string AddressEnd { get; set; } = string.Empty;


	public string Status { get; set; } = string.Empty;


	public TimeSpan TotalTime { get; set; } = TimeSpan.Zero;


	public string RouteLink { get; set; } = string.Empty;


	public BC13DataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations)
	{
		try
		{
			if (zdatas.Count < 2)
			{
				setValid(valid: false);
				return;
			}
			setValid(valid: true);
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			LicensePlate = device.NumberPlate;
			TimeStart = first.timestamp.ToString("HH:mm:ss dd/MM/yyyy");
			TimeEnd = last.timestamp.ToString("HH:mm:ss dd/MM/yyyy");
			TotalTime = last.timestamp - first.timestamp;
			AddressStart = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			AddressEnd = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			if (first.input12 == 1)
			{
				Status = "Bật";
			}
			if (first.input12 == 0)
			{
				Status = "Tắt";
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC13DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
