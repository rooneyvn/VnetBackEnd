using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC16DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string TransportType { get; set; }

	public DateTime DateTime { get; set; }

	public double SpeedAvg { get; set; }

	public double SpeedMax { get; set; }

	public string Coordinate { get; set; }

	public string Address { get; set; } = string.Empty;


	public string Notes { get; set; } = string.Empty;


	public BC16DataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations)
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
			Coordinate = first.latitude + "," + first.longitude;
			Address = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			DateTime = first.timestamp;
			SpeedMax = device.TransportType.MaxSpeed;
			SpeedAvg = zdatas.Average((ZData a) => a.speed);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC17DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
