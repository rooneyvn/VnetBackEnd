using System;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC14DataModel : ReportDataModelAbstract
{
	public DateTime TimeSend { get; set; }

	public string Coordinate { get; set; }

	public string Address { get; set; }

	public string Note { get; set; } = string.Empty;


	public BC14DataModel()
	{
	}

	public BC14DataModel(DateTime timeSend, double latitude, double longitude, string address)
	{
		TimeSend = timeSend;
		Coordinate = latitude + "," + longitude;
		Address = address;
	}
}
