using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class TripInfo : ReportDataModelAbstract
{
	public int No { get; set; }

	public DateTime StartTime { get; set; }

	public DateTime EndTime { get; set; }

	public string Address { get; set; } = string.Empty;


	public double Distance { get; set; }

	public string Duration { get; set; } = string.Empty;


	public int Type { get; set; }

	public TripInfo()
	{
	}

	public TripInfo(ZData start, ZData end, int type, DeviceInfo device, int number, List<VitriotoLocation> locations)
	{
		double distance_coefficient = ((start.param_distance == 0.0) ? device.ParamDistance : start.param_distance);
		No = number;
		Type = type;
		StartTime = start.timestamp;
		EndTime = end.timestamp;
		Address = AddressLookup.TakeAddress(start.latitude, start.longitude, locations);
		TimeSpan duration = EndTime - StartTime;
		Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m {duration.Seconds}s";
		double distance = MF.CalcDistance(start.latitude, start.longitude, end.latitude, end.longitude);
		TimeSpan difTime = end.timestamp - start.timestamp;
		double speed = distance / (difTime.TotalSeconds / 3600.0);
		if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
		{
			Distance = distance * distance_coefficient;
		}
	}

	public TripInfo(List<ZData> zdatas, int type, DeviceInfo device, int number, List<VitriotoLocation> locations)
	{
		ZData start = zdatas.First();
		ZData end = zdatas.Last();
		double distance_coefficient = ((start.param_distance == 0.0) ? device.ParamDistance : start.param_distance);
		No = number;
		Type = type;
		StartTime = start.timestamp;
		EndTime = end.timestamp;
		Address = AddressLookup.TakeAddress(start.latitude, start.longitude, locations);
		TimeSpan duration = EndTime - StartTime;
		Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m {duration.Seconds}s";
		Distance = MF.CalcTotalDistance(zdatas, distance_coefficient);
	}
}
