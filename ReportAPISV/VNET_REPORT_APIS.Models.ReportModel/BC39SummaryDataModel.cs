using System;
using System.Collections.Generic;
using System.Linq;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC39SummaryDataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; }

	public int TotalLostGPS { get; set; }

	public TimeSpan TotalTimeLostGPS { get; set; } = TimeSpan.Zero;


	public int TotalLostGPRS { get; set; }

	public TimeSpan TotalTimeLostGPRS { get; set; } = TimeSpan.Zero;


	public BC39SummaryDataModel(KeyValuePair<string, List<BC39DataModel>> device)
	{
		setValid(valid: true);
		try
		{
			LicensePlate = device.Key;
			TotalLostGPS = device.Value.Count((BC39DataModel x) => x.Status == "Mất GPS");
			TotalLostGPRS = device.Value.Count((BC39DataModel x) => x.Status == "Mất GPRS");
			TotalTimeLostGPS = TimeSpan.FromSeconds(device.Value.Where((BC39DataModel x) => x.Status == "Mất GPS").Sum((BC39DataModel x) => x.TimeLost.Seconds));
			TotalTimeLostGPRS = TimeSpan.FromSeconds(device.Value.Where((BC39DataModel x) => x.Status == "Mất GPRS").Sum((BC39DataModel x) => x.TimeLost.Seconds));
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC39DataModel() error " + ex.Message);
			setValid(valid: false);
		}
	}
}
