using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC44DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string DriverName { get; set; } = string.Empty;


	public string DriverLicenseNumber { get; set; } = string.Empty;


	public string LicensePlate { get; set; } = string.Empty;


	public string DateData { get; set; }

	public string TimeStart { get; set; }

	public string TimeEnd { get; set; }

	public string TotalTimeDriving { get; set; }

	public string TotalTimeRemaining { get; set; }

	public string CoordinateStart { get; set; }

	public string CoordinateEnd { get; set; }

	public string AddressStart { get; set; }

	public string AddressEnd { get; set; }

	public BC44DataModel(List<BC44Data> datas, long totalTimeDriving, int number, REPORT_TYPE reportType)
	{
		BC44Data first = datas.OrderBy((BC44Data x) => x.TimeStart).ToList().First();
		BC44Data last = datas.OrderBy((BC44Data x) => x.TimeEnd).ToList().Last();
		No = number;
		DriverName = first.DriverName;
		DriverLicenseNumber = first.DriverLicenseNumber;
		if (reportType == REPORT_TYPE.DRIVER)
		{
			LicensePlate = "";
		}
		if (reportType == REPORT_TYPE.DRIVER_VEHICLE)
		{
			LicensePlate = first.LicensePlate;
		}
		DateData = first.DateData;
		TotalTimeDriving = DateTimeUtils.SecondsToStringHHMMSS(totalTimeDriving);
		TotalTimeRemaining = DateTimeUtils.SecondsToStringHHMMSS(Constants.TIME_DRIVING_10H - totalTimeDriving);
		TimeStart = first.TimeStart;
		TimeEnd = last.TimeEnd;
		AddressStart = first.AddressStart;
		AddressEnd = last.AddressEnd;
		CoordinateStart = first.CoordinateStart;
		CoordinateEnd = last.CoordinateEnd;
	}
}
