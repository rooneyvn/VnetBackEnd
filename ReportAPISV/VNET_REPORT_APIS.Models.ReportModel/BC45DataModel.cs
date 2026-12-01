using System;
using System.Collections.Generic;
using System.Linq;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC45DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string DriverName { get; set; }

	public string DriverLicenseNumber { get; set; }

	public DateTime TimeStart { get; set; }

	public DateTime TimeEnd { get; set; }

	public TimeSpan TotalTimeDriving { get; set; }

	public TimeSpan TotalTimeRemaining { get; set; }

	public string CoordinateStart { get; set; }

	public string CoordinateEnd { get; set; }

	public string AddressStart { get; set; }

	public string AddressEnd { get; set; }

	public double TotalDistance { get; set; }

	public int NumberOfDriving { get; set; }

	public BC45DataModel(List<BC45Data> datas, long totalTimeDriving, int number, REPORT_TYPE reportType, string date)
	{
		try
		{
			BC45Data first = datas.OrderBy((BC45Data x) => x.TimeStart).ToList().First();
			BC45Data last = datas.OrderBy((BC45Data x) => x.TimeEnd).ToList().Last();
			setValid(valid: true);
			No = number;
			DriverName = first.DriverName;
			DriverLicenseNumber = first.DriverLicenseNumber;
			if (REPORT_TYPE.DRIVER.Equals(reportType))
			{
				LicensePlate = "";
			}
			if (REPORT_TYPE.DRIVER_VEHICLE.Equals(reportType))
			{
				LicensePlate = first.LicensePlate;
			}
			TimeStart = first.TimeStart;
			TimeEnd = last.TimeEnd;
			TotalTimeDriving = TimeSpan.FromSeconds(totalTimeDriving);
			TotalTimeRemaining = TimeSpan.FromSeconds(Constants.TIME_DRIVING_48H) - TotalTimeDriving;
			CoordinateStart = first.CoordinateStart;
			CoordinateEnd = last.CoordinateEnd;
			AddressStart = first.AddressStart;
			AddressEnd = last.AddressEnd;
			TotalDistance = datas.Sum((BC45Data x) => x.TotalDistance);
			NumberOfDriving = (from x in datas
				group x by x.DateData).Count();
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC45DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
