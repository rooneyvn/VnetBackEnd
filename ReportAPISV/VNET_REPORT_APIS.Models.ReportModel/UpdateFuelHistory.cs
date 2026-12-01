namespace VNET_REPORT_APIS.Models.ReportModel;

public class UpdateFuelHistory : ReportDataModelAbstract
{
	public int No { get; set; }

	public string StartTime { get; set; } = string.Empty;


	public string StartAddress { get; set; } = string.Empty;


	public double StartFuelNumber { get; set; }

	public string EndTime { get; set; } = string.Empty;


	public string EndAddress { get; set; } = string.Empty;


	public double EndFuelNumber { get; set; }

	public double ChangeFuelNumber { get; set; }

	public string LinkRoute { get; set; } = string.Empty;


	public UpdateFuelHistory(FuelChangeData fuelChangeData, int Number)
	{
		No = Number;
		StartTime = fuelChangeData.StartTime;
		StartAddress = fuelChangeData.StartAddress;
		StartFuelNumber = fuelChangeData.StartFuelNumber;
		EndTime = fuelChangeData.EndTime;
		EndAddress = fuelChangeData.EndAddress;
		EndFuelNumber = fuelChangeData.EndFuelNumber;
		ChangeFuelNumber = fuelChangeData.ChangeFuelNumber;
	}
}
