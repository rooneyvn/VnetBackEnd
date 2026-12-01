using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC37DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string TransportType { get; set; }

	public int TotalOverSpeed5To10 { get; set; }

	public int TotalOverSpeed10To20 { get; set; }

	public int TotalOverSpeed20To35 { get; set; }

	public int TotalOverSpeedAbove35 { get; set; }

	public int TotalOverSpeed { get; set; }

	public double TotalOverSpeedAbove1000KM { get; set; }

	public double TotalDistanceOverSpeed { get; set; }

	public double TotalDistance { get; set; }

	public double PercentOverSpeed { get; set; }

	public string TotalTimeOverSpeed { get; set; }

	public TimeSpan TotalTime { get; set; }

	public double PercentTimeOverSpeed { get; set; }

	public string Note { get; set; } = string.Empty;


	public BC37DataModel(List<List<ZData>> datas, DeviceInfo device, int Number, double totalDistance, TimeSpan TotalTimeDriving)
	{
		try
		{
			setValid(valid: true);
			No = Number;
			LicensePlate = device.NumberPlate;
			TransportType = device.TransportType.NameVi;
			TotalDistance = totalDistance;
			TotalTime = TotalTimeDriving;
			long total_time_over_speed = 0L;
			foreach (List<ZData> data in datas)
			{
				double avgSpeed = data.Sum((ZData x) => x.speed) / (double)data.Count;
				double num = avgSpeed - (double)device.TransportType.MaxSpeed;
				if (num >= 5.0)
				{
					if (!(num < 10.0))
					{
						if (!(num < 20.0))
						{
							if (num < 35.0)
							{
								TotalOverSpeed20To35++;
							}
							else
							{
								TotalOverSpeedAbove35++;
							}
						}
						else
						{
							TotalOverSpeed10To20++;
						}
					}
					else
					{
						TotalOverSpeed5To10++;
					}
				}
				for (int i = 0; i < data.Count - 1; i++)
				{
					double distance_coefficient = ((data[i].param_distance == 0.0) ? device.ParamDistance : data[i].param_distance);
					double distance = MF.CalcDistance(data[i].latitude, data[i].longitude, data[i + 1].latitude, data[i + 1].longitude);
					TimeSpan difTime = data[i + 1].timestamp - data[i].timestamp;
					double speed = distance / (difTime.TotalSeconds / 3600.0);
					if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
					{
						TotalDistanceOverSpeed += distance * distance_coefficient;
					}
				}
				total_time_over_speed += data.Last().timestamp_utc - data.First().timestamp_utc;
			}
			TotalTimeOverSpeed = DateTimeUtils.SecondsToStringHHMMSS(total_time_over_speed);
			TotalOverSpeed = datas.Count;
			PercentOverSpeed = TotalDistanceOverSpeed * 100.0 / totalDistance;
			PercentTimeOverSpeed = (double)(total_time_over_speed * 100) / (double)TotalTimeDriving.Seconds;
			TotalOverSpeedAbove1000KM = (double)TotalOverSpeed * TotalDistance / 1000.0;
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC37DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
