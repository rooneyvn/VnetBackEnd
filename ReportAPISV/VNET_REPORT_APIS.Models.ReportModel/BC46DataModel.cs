namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC46DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string Username { get; set; }

	public string LicensePlate { get; set; }

	public string DeviceId { get; set; }

	public string DeviceType { get; set; }

	public string TypeError { get; set; }

	public string NameError { get; set; }

	public string TimeStart { get; set; }

	public string TimeEnd { get; set; }

	public string NameBox { get; set; }
}
