namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC20DataModel : ReportDataModelAbstract
{
	public string DriverName { get; set; } = string.Empty;


	public string DriverLicenseNumber { get; set; } = string.Empty;


	public double TotalDistance { get; set; }

	public double PercentOverSpeed5To10 { get; set; }

	public double PercentOverSpeed10To20 { get; set; }

	public double PercentOverSpeed20To35 { get; set; }

	public double PercentOverSpeedAbove35 { get; set; }

	public int TotalOverSpeed5To10 { get; set; }

	public int TotalOverSpeed10To20 { get; set; }

	public int TotalOverSpeed20To35 { get; set; }

	public int TotalOverSpeedAbove35 { get; set; }

	public int TotalDrivingOver4h { get; set; }

	public string Notes { get; set; }

	public void ProcessPercentageOverSpeed()
	{
		int totalOverSpeed = TotalOverSpeed5To10 + TotalOverSpeed10To20 + TotalOverSpeed20To35 + TotalOverSpeedAbove35;
		if (totalOverSpeed > 0)
		{
			PercentOverSpeed5To10 = (double)TotalOverSpeed5To10 / (double)totalOverSpeed;
			PercentOverSpeed10To20 = (double)TotalOverSpeed10To20 / (double)totalOverSpeed;
			PercentOverSpeed20To35 = (double)TotalOverSpeed20To35 / (double)totalOverSpeed;
			PercentOverSpeedAbove35 = (double)TotalOverSpeedAbove35 / (double)totalOverSpeed;
		}
	}
}
