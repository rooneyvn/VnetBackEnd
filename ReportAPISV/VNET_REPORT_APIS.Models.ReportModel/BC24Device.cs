namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC24Device
{
	public string DeviceName { get; set; } = string.Empty;


	public long DeviceId { get; set; }

	public BC24Device(DeviceInfo device)
	{
		DeviceId = device.Id;
		DeviceName = (string.IsNullOrEmpty(device.NumberPlate) ? device.Name : device.NumberPlate);
	}
}
