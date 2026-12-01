using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC05DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; } = string.Empty;


	public string DriverName { get; set; } = string.Empty;


	public string DriverLicenseNumber { get; set; } = string.Empty;


	public string OperationType { get; set; } = string.Empty;


	public DateTime ViolationStartTime { get; set; }

	public DateTime ViolationEndTime { get; set; }

	public TimeSpan ViolationDuration { get; set; }

	public double MaxSpeedDuringViolation { get; set; }

	public double AverageSpeedDuringViolation { get; set; }

	public double SpeedLimit { get; set; }

	public string ViolationCoordinates { get; set; } = string.Empty;


	public string ViolationLocation { get; set; } = string.Empty;


	public string Notes { get; set; } = string.Empty;


	public BC05DataModel()
	{
	}

	public BC05DataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations)
	{
		LicensePlate = device.NumberPlate;
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			dynamic obj = ((first.driver_info == null) ? null : JsonConvert.DeserializeObject<object>(first.driver_info));
			if (obj != null && obj.Name != null)
			{
				DriverName = (string)obj.Name;
			}
			if (obj != null && obj.License != null)
			{
				DriverLicenseNumber = (string)obj.License;
			}
			OperationType = device.TransportType.NameVi;
			ViolationStartTime = zdatas.First().timestamp;
			ViolationEndTime = zdatas.Last().timestamp;
			ViolationDuration = ViolationEndTime - ViolationStartTime;
			MaxSpeedDuringViolation = zdatas.Max((ZData z) => z.speed);
			SpeedLimit = device.TransportType.MaxSpeed;
			ViolationCoordinates = $"{zdatas.First().latitude}, {zdatas.First().longitude}";
			ViolationLocation = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			Notes = "Speed violation detected";
			AverageSpeedDuringViolation = zdatas.Average((ZData z) => z.speed);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC05DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
