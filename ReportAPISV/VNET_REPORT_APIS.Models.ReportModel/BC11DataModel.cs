using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC11DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; } = string.Empty;


	public DateTime TimeTurnOn { get; set; }

	public DateTime TimeTurnOff { get; set; }

	public TimeSpan TotalTurnOnTime { get; set; } = TimeSpan.Zero;


	public TimeSpan TotalTurnOnAirTimeWhenStopEngine { get; set; } = TimeSpan.Zero;


	public string AddressStart { get; set; } = string.Empty;


	public string AddressEnd { get; set; } = string.Empty;


	public string RouteLink { get; set; } = string.Empty;


	public BC11DataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations)
	{
		LicensePlate = device.NumberPlate;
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
			TimeTurnOn = first.timestamp;
			AddressStart = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			TimeTurnOff = last.timestamp;
			AddressEnd = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			TotalTurnOnTime = last.timestamp - first.timestamp;
			RouteLink = string.Format("/{0}/{1}", device.Id, "vehicleRoute");
			long timeTurnOnAirWhenStopEngine = 0L;
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				ZData zdata_next = zdatas[i + 1];
				if (zdata.speed == 0.0)
				{
					TotalTurnOnAirTimeWhenStopEngine += zdata_next.timestamp - zdata.timestamp;
				}
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC11DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
