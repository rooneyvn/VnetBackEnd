using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC18DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string TransportType { get; set; }

	public DateTime TimeStart { get; set; }

	public TimeSpan TimeDuration { get; set; }

	public DateTime TimeEnd { get; set; }

	public string Coordinate { get; set; }

	public string Address { get; set; }

	public string Notes { get; set; } = string.Empty;


	public BC18DataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations)
	{
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			TransportType = device.TransportType.NameVi;
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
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
			TimeStart = first.timestamp;
			TimeEnd = last.timestamp;
			TimeDuration = last.timestamp - first.timestamp;
			Coordinate = first.latitude + "," + first.longitude;
			Address = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC18DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
