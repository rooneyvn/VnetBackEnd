using System;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC23DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string NumberPlate { get; set; }

	public DateTime TimeCaptured { get; set; }

	public string Coordinate { get; set; }

	public double Speed { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string Channel { get; set; }

	public string Address { get; set; }

	public string ImageLink { get; set; }
}
