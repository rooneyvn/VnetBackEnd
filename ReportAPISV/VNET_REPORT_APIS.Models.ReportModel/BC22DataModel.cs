using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC22DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string TransportType { get; set; }

	public DateTime TimeStart { get; set; }

	public string CoordinateStart { get; set; }

	public string AddressStart { get; set; }

	public DateTime TimeEnd { get; set; }

	public string CoordinateEnd { get; set; }

	public string AddressEnd { get; set; }

	public TimeSpan TimeDuration { get; set; }

	public string Notes { get; set; }

	public BC22DataModel(DeviceInfo device, List<List<ZData>> lstZdatas, int number, bool isOver48h, List<VitriotoLocation> locations)
	{
		if (lstZdatas.Count < 1)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			No = number;
			TransportType = device.TransportType.NameVi;
			ZData first = lstZdatas.First().First();
			ZData last = lstZdatas.Last().Last();
			LicensePlate = device.NumberPlate;
			dynamic obj = ((first.driver_info == null) ? null : JsonConvert.DeserializeObject<object>(first.driver_info));
			if (obj != null && obj.Name != null)
			{
				DriverName = (string)obj.Name;
			}
			if (obj != null && obj.License != null)
			{
				DriverLicenseNumber = (string)obj.License;
			}
			CoordinateStart = first.latitude + "," + first.longitude;
			CoordinateEnd = last.latitude + "," + last.longitude;
			TimeStart = first.timestamp;
			TimeEnd = last.timestamp;
			AddressStart = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			AddressEnd = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			long totalTime = 0L;
			foreach (List<ZData> zdatas in lstZdatas)
			{
				totalTime += zdatas.Last().timestamp_utc - zdatas.First().timestamp_utc;
			}
			if (isOver48h && totalTime < Constants.TIME_DRIVING_48H)
			{
				setValid(valid: false);
			}
			TimeDuration = TimeSpan.FromSeconds(totalTime);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC22DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
