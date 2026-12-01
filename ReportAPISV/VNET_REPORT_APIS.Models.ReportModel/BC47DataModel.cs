using System;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC47DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string NumberPlate { get; set; }

	public DateTime TimeIn { get; set; }

	public DateTime TimeOut { get; set; }

	public string LocationName { get; set; }

	public TimeSpan Duration { get; set; }

	public string RouteLink { get; set; } = string.Empty;


	public BC47DataModel()
	{
	}

	public BC47DataModel(DeviceInfo deviceInfo, ZData zdataIn, string locationName)
	{
		No = 1;
		NumberPlate = deviceInfo.NumberPlate;
		TimeIn = zdataIn.timestamp;
		LocationName = locationName;
	}

	public BC47DataModel processWithTimeOut(ZData zdataOut)
	{
		TimeOut = zdataOut.timestamp;
		Duration = TimeOut - TimeIn;
		return this;
	}
}
