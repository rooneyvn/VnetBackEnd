namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC24FuelHistoryModel
{
	public ReportTemplate Summary { get; set; } = new ReportTemplate();


	public ReportTemplate FuelChange { get; set; } = new ReportTemplate();


	public BC24FuelHistoryModel()
	{
	}

	public BC24FuelHistoryModel(ReportTemplate summaryFuel, ReportTemplate fuelChange)
		: this()
	{
		Summary = summaryFuel;
		FuelChange = fuelChange;
	}
}
