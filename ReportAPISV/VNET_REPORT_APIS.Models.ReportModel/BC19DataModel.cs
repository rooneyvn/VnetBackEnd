using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC19DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; }

	public string TransportType { get; set; }

	public double TotalDistance { get; set; }

	public double PercentOverSpeed5To10 { get; set; }

	public double PercentOverSpeed10To20 { get; set; }

	public double PercentOverSpeed20To35 { get; set; }

	public double PercentOverSpeedAbove35 { get; set; }

	public int TotalOverSpeed5To10 { get; set; }

	public int TotalOverSpeed10To20 { get; set; }

	public int TotalOverSpeed20To35 { get; set; }

	public int TotalOverSpeedAbove35 { get; set; }

	public int TotalStop { get; set; }

	public string Notes { get; set; }

	public BC19DataModel(List<ZData> zdatas, DeviceInfo device, Dictionary<DateTime, List<ZData>> lstOverSpeed)
	{
		List<ZData> listZdataZeroSpeed = new List<ZData>();
		bool needToPack = false;
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			TransportType = device.TransportType.NameVi;
			LicensePlate = device.NumberPlate;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					if (listZdataZeroSpeed.Count > 0)
					{
						TotalStop++;
						listZdataZeroSpeed.Clear();
					}
				}
				else
				{
					listZdataZeroSpeed.Add(zdata);
				}
				if (i < zdatas.Count - 1)
				{
					double distance_coefficient = ((zdata.param_distance == 0.0) ? device.ParamDistance : zdata.param_distance);
					ZData zdata_next = zdatas[i + 1];
					double distance = MF.CalcDistance(zdata_next.latitude, zdata_next.longitude, zdata.latitude, zdata.longitude);
					TimeSpan difTime = zdata_next.timestamp - zdata.timestamp;
					double speed = distance / (difTime.TotalSeconds / 3600.0);
					if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
					{
						TotalDistance += distance * distance_coefficient;
					}
				}
			}
			foreach (KeyValuePair<DateTime, List<ZData>> item in lstOverSpeed)
			{
				item.Deconstruct(out var _, out var value);
				List<ZData> data = value;
				double avgSpeed = data.Average((ZData x) => x.speed);
				double num = avgSpeed - (double)device.TransportType.MaxSpeed;
				if (!(num >= 5.0))
				{
					continue;
				}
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
			int totalOverSpeed = TotalOverSpeed5To10 + TotalOverSpeed10To20 + TotalOverSpeed20To35 + TotalOverSpeedAbove35;
			if (totalOverSpeed > 0)
			{
				PercentOverSpeed5To10 = (double)TotalOverSpeed5To10 / (double)totalOverSpeed;
				PercentOverSpeed10To20 = (double)TotalOverSpeed10To20 / (double)totalOverSpeed;
				PercentOverSpeed20To35 = (double)TotalOverSpeed20To35 / (double)totalOverSpeed;
				PercentOverSpeedAbove35 = (double)TotalOverSpeedAbove35 / (double)totalOverSpeed;
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC19DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
