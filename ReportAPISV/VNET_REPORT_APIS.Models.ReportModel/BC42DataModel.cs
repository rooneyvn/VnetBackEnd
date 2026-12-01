using System;
using System.Collections.Generic;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC42DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string TransportType { get; set; }

	public int TotalNotFrequencyDataTransmission { get; set; }

	public int TotalNotDataTransmission { get; set; }

	public int TotalMissingDataTransmission { get; set; }

	public long TotalTimeSend { get; set; }

	public string TravelingMonitorProvider { get; set; } = "Công ty Cổ phần Công nghệ Điện tử & Viễn thông Việt Nam";


	public string DateReport { get; set; } = DateTime.Now.ToString("dd/MM/yyyy");


	public string Note { get; set; } = string.Empty;


	public BC42DataModel(string date, DeviceInfo device, List<ZData> zdatas, int number)
	{
		if (zdatas.Count < 1)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			No = number;
			LicensePlate = device.NumberPlate;
			TransportType = device.TransportType.NameVi;
			DateReport = date;
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC42DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
