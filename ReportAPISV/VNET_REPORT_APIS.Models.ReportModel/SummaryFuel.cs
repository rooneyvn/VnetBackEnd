namespace VNET_REPORT_APIS.Models.ReportModel;

public class SummaryFuel : ReportDataModelAbstract
{
	public double FirstRemainingFuel { get; set; }

	public double FillFuel { get; set; }

	public double DischargeFuel { get; set; }

	public double ConsumptionFuel { get; set; }

	public double FinalRemainingFuel { get; set; }
}
