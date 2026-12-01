using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC29DataModel : ReportDataModelAbstract
{
	public int RowNumber { get; set; }

	public string StartAddress { get; set; }

	public string StartDateTime { get; set; }

	public string EndAddress { get; set; }

	public string EndDateTime { get; set; }

	public TimeSpan TimeStop { get; set; }

	public BC29DataModel(List<ZData> lstZdataSpeedGreaterZero, List<ZData> lstZdataSpeedZero, int rowNumber, long time_stop, List<VitriotoLocation> locations)
	{
		if (lstZdataSpeedGreaterZero.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			TimeStop = lstZdataSpeedZero.Last().timestamp - lstZdataSpeedGreaterZero.First().timestamp;
			long totalTimeStop = lstZdataSpeedZero.Last().timestamp_utc - lstZdataSpeedZero.First().timestamp_utc;
			if (totalTimeStop < time_stop)
			{
				setValid(valid: false);
				return;
			}
			RowNumber = rowNumber;
			ZData first = lstZdataSpeedGreaterZero.First();
			ZData last = lstZdataSpeedGreaterZero.Last();
			StartAddress = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			StartDateTime = first.timestamp.ToString("HH:mm");
			EndAddress = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			EndDateTime = last.timestamp.ToString("HH:mm");
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC29DataModel() for deviceId  error " + ex.Message);
			setValid(valid: false);
		}
	}
}
