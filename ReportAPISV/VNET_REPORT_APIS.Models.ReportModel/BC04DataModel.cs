using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC04DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; } = string.Empty;


	public List<TripInfo> tripInfos { get; set; } = new List<TripInfo>();


	public BC04SummaryDataModel summaryData { get; set; } = new BC04SummaryDataModel();


	public BC04DataModel()
	{
	}

	public BC04DataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations)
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
			summaryData.TotalMovingTime = TimeSpan.Zero;
			summaryData.TotalStoppedTime = TimeSpan.Zero;
			summaryData.TotalGpsSignalLossTime = TimeSpan.Zero;
			summaryData.TotalGprsSignalLossTime = TimeSpan.Zero;
			int status = 0;
			int preStatus = -1;
			bool needToPack = false;
			List<ZData> lstZdata = new List<ZData>();
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			TimeSpan firstLossTime = first.timestamp - first.timestamp.Date;
			if (firstLossTime > TimeSpan.FromMinutes(15.0))
			{
				ZData zdata2 = new ZData
				{
					timestamp = first.timestamp.Date
				};
				summaryData.TotalGprsSignalLossTime += firstLossTime;
				TripInfo lostGPRSTrip3 = new TripInfo(zdata2, first, 3, device, tripInfos.Count + 1, locations);
				tripInfos.Add(lostGPRSTrip3);
			}
			TimeSpan lastLossTime = last.timestamp.Date.AddDays(1.0) - last.timestamp;
			DateTime gmt7Now = DateTime.UtcNow.AddMinutes(420.0);
			if (gmt7Now.Date == last.timestamp.Date)
			{
				lastLossTime = gmt7Now - last.timestamp;
			}
			if (lastLossTime > TimeSpan.FromMinutes(15.0))
			{
				ZData zdata_next2 = new ZData
				{
					timestamp = last.timestamp + lastLossTime
				};
				summaryData.TotalGprsSignalLossTime += lastLossTime;
				TripInfo lostGPRSTrip2 = new TripInfo(last, zdata_next2, 3, device, tripInfos.Count + 1, locations);
				tripInfos.Add(lostGPRSTrip2);
			}
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				ZData zdata_next = ((i == zdatas.Count - 1) ? zdata : zdatas[i + 1]);
				TimeSpan difTime = zdata_next.timestamp - zdata.timestamp;
				double distance_coefficient = ((zdata.param_distance == 0.0) ? device.ParamDistance : zdata.param_distance);
				lstZdata.Add(zdata);
				ZData firstData = lstZdata.First();
				if (AddressLookup.TakeAddress(firstData.latitude, firstData.longitude, locations) != AddressLookup.TakeAddress(zdata.latitude, zdata.longitude, locations))
				{
					needToPack = true;
				}
				if (zdata.speed > 0.0 && difTime <= TimeSpan.FromMinutes(15.0))
				{
					summaryData.TotalMovingTime += difTime;
					status = 0;
				}
				if (zdata.speed == 0.0 && difTime <= TimeSpan.FromMinutes(15.0))
				{
					summaryData.TotalStoppedTime += difTime;
					status = 1;
				}
				if ((zdata.satellites == 0 || zdata.satellites == 255) && difTime <= TimeSpan.FromMinutes(15.0))
				{
					summaryData.TotalGpsSignalLossTime += difTime;
					status = 2;
				}
				if (difTime > TimeSpan.FromMinutes(15.0))
				{
					summaryData.TotalGprsSignalLossTime += difTime;
					needToPack = true;
				}
				if (preStatus == -1)
				{
					preStatus = status;
				}
				else if (preStatus != status)
				{
					needToPack = true;
				}
				double distance = MF.CalcDistance(zdata_next.latitude, zdata_next.longitude, zdata.latitude, zdata.longitude);
				double speed = distance / (difTime.TotalSeconds / 3600.0);
				if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
				{
					summaryData.TotalDistance += distance * distance_coefficient;
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					if (lstZdata.Count > 1)
					{
						TripInfo trip = new TripInfo(lstZdata, preStatus, device, tripInfos.Count + 1, locations);
						tripInfos.Add(trip);
					}
					if (difTime > TimeSpan.FromMinutes(15.0))
					{
						TripInfo lostGPRSTrip = new TripInfo(zdata, zdata_next, 3, device, tripInfos.Count + 1, locations);
						tripInfos.Add(lostGPRSTrip);
					}
					preStatus = status;
					lstZdata.Clear();
					needToPack = false;
					if (difTime <= TimeSpan.FromMinutes(15.0))
					{
						lstZdata.Add(zdata);
					}
					else
					{
						preStatus = -1;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC04DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
