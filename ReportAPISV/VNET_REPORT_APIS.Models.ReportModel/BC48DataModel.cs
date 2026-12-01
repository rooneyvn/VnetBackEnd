using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC48DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; } = string.Empty;


	public DateTime StartDate { get; set; } = DateTime.Today;


	public string StartAdress { get; set; } = string.Empty;


	public DateTime EndDate { get; set; } = DateTime.Today;


	public string EndAdress { get; set; } = string.Empty;


	public string Status { get; set; } = string.Empty;


	public TimeSpan Duration { get; set; } = TimeSpan.Zero;


	public string RouterLink { get; set; } = string.Empty;


	public BC48DataModel(DeviceInfo device, List<ZData> zdatas, int no, List<VitriotoLocation> locations)
	{
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			setValid(valid: true);
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			LicensePlate = device.NumberPlate;
			StartDate = first.timestamp;
			StartAdress = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			EndDate = last.timestamp;
			EndAdress = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			Duration = last.timestamp - first.timestamp;
			Status = ((first.input13 == 0) ? "Đóng cửa" : "Mở cửa");
		}
		catch (Exception e)
		{
			Console.WriteLine(e);
			throw;
		}
	}
}
