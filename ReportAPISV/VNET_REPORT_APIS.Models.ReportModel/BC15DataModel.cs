using System;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC15DataModel : ReportDataModelAbstract
{
	public DateTime TimeSend { get; set; }

	public string HistorySpeed { get; set; }

	public string Address { get; set; }

	public string Notes { get; set; } = string.Empty;


	public BC15DataModel()
	{
	}

	public BC15DataModel(DateTime timeSend, string historySpeed, string address)
	{
		TimeSend = timeSend;
		HistorySpeed = historySpeed;
		Address = address;
	}
}
