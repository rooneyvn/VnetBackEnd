using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC36DataModel : ReportDataModelAbstract
{
	public long No { get; set; }

	public string DateViolation { get; set; }

	public string LicensePlate { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public string TimeStartViolation { get; set; }

	public string TimeEndViolation { get; set; }

	public string TotalViolation { get; set; }

	public string StartCoordinateViolation { get; set; }

	public string EndCoordinateViolation { get; set; }

	public string StartAddressViolation { get; set; }

	public string EndAddressViolation { get; set; }

	public double ViolationSpeed { get; set; }

	public double LimitSpeed { get; set; }

	public double ViolationDistance { get; set; }

	public string Note { get; set; } = string.Empty;


	public string RouterLink { get; set; } = string.Empty;


	public BC36DataModel(List<ZData> zdatas, DeviceInfo device, int Number, List<VitriotoLocation> locations)
	{
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			setValid(valid: true);
			No = Number;
			LicensePlate = device.NumberPlate;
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
			DateViolation = first.timestamp.ToString("dd-MM-yyyy");
			TimeStartViolation = first.timestamp.ToString("HH:mm:ss");
			TimeEndViolation = last.timestamp.ToString("HH:mm:ss");
			TotalViolation = DateTimeUtils.SecondsToStringHHMMSS(last.timestamp_utc - first.timestamp_utc);
			StartCoordinateViolation = first.latitude + "," + first.longitude;
			EndCoordinateViolation = last.latitude + "," + last.longitude;
			StartAddressViolation = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			EndAddressViolation = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			LimitSpeed = device.TransportType.MaxSpeed;
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				double distance_coefficient = ((zdatas[i].param_distance == 0.0) ? device.ParamDistance : zdatas[i].param_distance);
				double distance = MF.CalcDistance(zdatas[i].latitude, zdatas[i].longitude, zdatas[i + 1].latitude, zdatas[i + 1].longitude);
				TimeSpan difTime = zdatas[i + 1].timestamp - zdatas[i].timestamp;
				double speed = distance / (difTime.TotalSeconds / 3600.0);
				if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
				{
					ViolationDistance += distance * distance_coefficient;
				}
			}
			ViolationSpeed = zdatas.Average((ZData x) => x.speed);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC36DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
