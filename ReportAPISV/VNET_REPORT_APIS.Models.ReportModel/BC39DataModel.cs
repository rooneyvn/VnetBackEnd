using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC39DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string TimeStart { get; set; }

	public string TimeEnd { get; set; }

	public TimeSpan TimeLost { get; set; }

	public string Status { get; set; }

	public string AddressStart { get; set; }

	public string AddressEnd { get; set; }

	public string RouterLink { get; set; } = string.Empty;


	public BC39DataModel(List<ZData> zdatas, int Number, List<VitriotoLocation> locations)
	{
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			No = Number;
			TimeStart = first.timestamp.ToString("dd/MM/yyyy HH:mm:ss");
			TimeEnd = last.timestamp.ToString("dd/MM/yyyy HH:mm:ss");
			TimeLost = last.timestamp - first.timestamp;
			AddressStart = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			AddressEnd = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			if (first.satellites == 0 || first.satellites == 255)
			{
				Status = "Mất GPS";
			}
			if (first.gsm_signal == 0)
			{
				Status = "Mất GPRS";
			}
			if (zdatas.Count == 2)
			{
				TimeSpan difTime = last.timestamp - first.timestamp;
				if (difTime > TimeSpan.FromMinutes(15.0))
				{
					Status = "Mất nguồn";
				}
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC39DataModel() error " + ex.Message);
			setValid(valid: false);
		}
	}
}
