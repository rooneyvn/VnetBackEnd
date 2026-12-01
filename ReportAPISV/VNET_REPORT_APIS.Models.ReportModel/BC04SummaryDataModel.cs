using System;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC04SummaryDataModel : ReportDataModelAbstract
{
	public double TotalDistance { get; set; }

	public TimeSpan TotalMovingTime { get; set; }

	public TimeSpan TotalStoppedTime { get; set; }

	public TimeSpan TotalGpsSignalLossTime { get; set; }

	public TimeSpan TotalGprsSignalLossTime { get; set; }
}
