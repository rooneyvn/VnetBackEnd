using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC08DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; } = string.Empty;


	public string DeviceGroup { get; set; } = string.Empty;


	public DateTime EngineStartTime { get; set; }

	public DateTime EngineEndTime { get; set; }

	public TimeSpan EngineRunningTime { get; set; }

	public string StartLocation { get; set; } = string.Empty;


	public string EndLocation { get; set; } = string.Empty;


	public string RouteLink { get; set; } = string.Empty;


	public BC08DataModel()
	{
	}

	public BC08DataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations)
	{
		LicensePlate = device.NumberPlate;
		DeviceGroup = "";
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			EngineStartTime = first.timestamp;
			StartLocation = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			EngineEndTime = last.timestamp;
			EndLocation = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			EngineRunningTime = EngineEndTime - EngineStartTime;
			RouteLink = string.Format("/{0}/{1}", device.Id, "vehicleRoute");
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC08DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
