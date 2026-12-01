namespace VNET_REPORT_APIS.Models.Others;

public class DriverModel
{
	public string DriverLicense { get; set; }

	public string PreDrivercode { get; set; }

	public int DrivingOver4hNo { get; set; }

	public int DrivingOver4hTime { get; set; }

	public double DrivingTime { get; set; }

	public long LastTimeDriving { get; set; }

	public string RFID { get; set; }

	public string Name { get; set; }

	public DriverInfo DriverInfo { get; set; } = new DriverInfo();


	public string PhoneNumber { get; set; } = string.Empty;


	public void ResetSummayDriver()
	{
		DrivingTime = 0.0;
		DrivingOver4hTime = 0;
		DrivingOver4hNo = 0;
	}
}
