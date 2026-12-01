using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC09DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; } = string.Empty;


	public string DateString { get; set; } = string.Empty;


	public string StartTime { get; set; } = string.Empty;


	public string EndTime { get; set; } = string.Empty;


	public string StatusEngine { get; set; } = string.Empty;


	public string GprsLossTime { get; set; }

	public string EngineOnTime { get; set; }

	public string EngineOffTime { get; set; }

	public BC09DataModel()
	{
	}

	public BC09DataModel(DeviceInfo device, List<ZData> zdatas, int no)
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
			No = no;
			TimeSpan LossTime = TimeSpan.Zero;
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			DateString = first.timestamp.ToString("dd/MM/yyyy");
			StartTime = first.timestamp.ToString("HH:mm:ss");
			EndTime = last.timestamp.ToString("HH:mm:ss");
			TimeSpan timeAction = TimeSpan.Zero;
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				ZData zdata_next = zdatas[i + 1];
				TimeSpan timeDiff = zdata_next.timestamp - zdata.timestamp;
				if (timeDiff > TimeSpan.FromMinutes(15.0))
				{
					LossTime += timeDiff;
				}
				timeAction += timeDiff;
			}
			if (zdatas.First().input10 == 1)
			{
				StatusEngine = "Mở máy";
				EngineOnTime = DateTimeUtils.FormatTimeSpan(timeAction);
			}
			else
			{
				StatusEngine = "Tắt máy";
				EngineOffTime = DateTimeUtils.FormatTimeSpan(timeAction);
			}
			GprsLossTime = DateTimeUtils.FormatTimeSpan(LossTime);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC09DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
