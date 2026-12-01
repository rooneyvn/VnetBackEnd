using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC35SummaryModel : ReportDataModelAbstract
{
	public string NumberPlate { get; set; } = string.Empty;


	public TimeSpan TotalTime { get; set; } = TimeSpan.Zero;


	public double TotalCount { get; set; }

	public double Total { get; set; }

	public double TotalDistance { get; set; }

	public TimeSpan TotalDistanceLostGPS { get; set; } = TimeSpan.Zero;


	public BC35SummaryModel(List<ZData> zdatas, BC35DataModel bc35DataModel)
	{
	}

	public BC35SummaryModel(string numberPlate)
	{
		NumberPlate = numberPlate;
	}

	public void addSummary(BC35DataModel bc35DataModel)
	{
		TotalCount += bc35DataModel.GetTotalPrice();
	}

	public void addDistanceAndInfo(List<ZData> zdatas, DeviceInfo deviceInfo)
	{
		TotalDistance += MF.CalcTotalDistance(zdatas, deviceInfo.ParamDistance);
		TotalTime += zdatas.Last().timestamp - zdatas.First().timestamp;
		ZData first = zdatas.First();
		ZData last = zdatas.Last();
		TimeSpan firstLossTime = first.timestamp - first.timestamp.Date;
		if (firstLossTime > TimeSpan.FromMinutes(15.0))
		{
			TotalDistanceLostGPS += firstLossTime;
		}
		TimeSpan lastLossTime = last.timestamp.Date.AddDays(1.0) - last.timestamp;
		DateTime gmt7Now = DateTime.UtcNow.AddMinutes(420.0);
		if (gmt7Now.Date == last.timestamp.Date)
		{
			lastLossTime = gmt7Now - last.timestamp;
		}
		if (lastLossTime > TimeSpan.FromMinutes(15.0))
		{
			TotalDistanceLostGPS += lastLossTime;
		}
		for (int i = 0; i < zdatas.Count - 1; i++)
		{
			ZData zdata = zdatas[i];
			ZData zdataNext = zdatas[i + 1];
			double distance_coefficient = ((zdata.param_distance == 0.0) ? deviceInfo.ParamDistance : zdata.param_distance);
			if (i < zdatas.Count - 1)
			{
				ZData zdata_next = zdatas[i + 1];
				TimeSpan difTime = zdata_next.timestamp - zdata.timestamp;
				if (difTime > TimeSpan.FromMinutes(15.0))
				{
					TotalDistanceLostGPS += difTime;
				}
			}
		}
	}
}
