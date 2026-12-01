using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using VNET_REPORT_APIS.Dao;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.DeviceData;

namespace VNET_REPORT_APIS.Utils;

public class ReportUtils
{
	public static Dictionary<DateTime, List<ZData>> GetListDataOverSpeed(List<ZData> zdatas, double max_allow_speed)
	{
		Dictionary<DateTime, List<ZData>> rs = new Dictionary<DateTime, List<ZData>>();
		if (zdatas.Count > 2)
		{
			List<ZData> listZdataOverSpeed = new List<ZData>();
			bool needToPack = false;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > max_allow_speed)
				{
					listZdataOverSpeed.Add(zdata);
				}
				else if (listZdataOverSpeed.Count > 0)
				{
					TimeSpan difTime = listZdataOverSpeed.Last().timestamp - listZdataOverSpeed.First().timestamp;
					if (difTime > TimeSpan.FromSeconds(Constants.TIME_CHECK_OVER_SPEED))
					{
						needToPack = true;
					}
					else
					{
						listZdataOverSpeed.Clear();
					}
				}
				if (needToPack)
				{
					rs[listZdataOverSpeed[0].timestamp] = new List<ZData>(listZdataOverSpeed);
					needToPack = false;
					listZdataOverSpeed.Clear();
				}
			}
		}
		return rs;
	}

	public static Dictionary<DateTime, List<ZSpeed>> GetListDataOverSpeed(List<ZSpeed> zdatas, double max_allow_speed)
	{
		Dictionary<DateTime, List<ZSpeed>> rs = new Dictionary<DateTime, List<ZSpeed>>();
		if (zdatas.Count > 2)
		{
			List<ZSpeed> listZdataOverSpeed = new List<ZSpeed>();
			bool needToPack = false;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZSpeed zdata = zdatas[i];
				if ((double)zdata.speed > max_allow_speed)
				{
					listZdataOverSpeed.Add(zdata);
				}
				else if (listZdataOverSpeed.Count > 0)
				{
					TimeSpan difTime = listZdataOverSpeed.Last().timestamp - listZdataOverSpeed.First().timestamp;
					if (difTime > TimeSpan.FromSeconds(Constants.TIME_CHECK_OVER_SPEED))
					{
						needToPack = true;
					}
					else
					{
						listZdataOverSpeed.Clear();
					}
				}
				if (needToPack)
				{
					rs[listZdataOverSpeed[0].timestamp] = new List<ZSpeed>(listZdataOverSpeed);
					needToPack = false;
					listZdataOverSpeed.Clear();
				}
			}
		}
		return rs;
	}

	public static string GenerateDeviceDataAsCSV(long device_id, DateTime from, DateTime to)
	{
		List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device_id, from, to);
		StringBuilder csvBuilder = new StringBuilder();
		csvBuilder.AppendLine("id,device_id,device_imei,username,timestamp_utc,updatetime_utc,timestamp,trktime,updatetime,latitude,longitude,altitude,satellites,speed,history,direction,address,gsm_signal,gsm_level,input1,input2,input3,input4,input5,input6,input7,input8,input9,input10,input11,input12,input13,input14,input15,odo1,odo2,odo3,odo4,odo5,power_out_status,power_voltage,battery_voltage,battery_percent,battery_level,battery_ischarged,memory_type,memory_status,device_temperature,device_uptime,status,status_duration,today_distance,today_move_duration,today_driving_total,today_driving_current,today_driving_over4h,input,mileage,geofence_id,driver_code,toll_station_id,driver_info");
		foreach (ZData zdata in zdatas)
		{
			DateTime updateTimeGmt7 = DateTime.UnixEpoch.AddSeconds(zdata.updatetime_utc).AddHours(7.0);
			StringBuilder stringBuilder = csvBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(61, 62, stringBuilder);
			handler.AppendFormatted(zdata.id);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.device_id);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.device_imei);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.username);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.timestamp_utc);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.updatetime_utc);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.timestamp);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.timestamp);
			handler.AppendLiteral(",");
			handler.AppendFormatted(updateTimeGmt7);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.latitude);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.longitude);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.altitude);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.satellites);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.speed);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.history);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.direction);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.address);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.gsm_signal);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.gsm_level);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input1);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input2);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input3);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input4);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input5);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input6);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input7);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input8);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input9);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input10);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input11);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input12);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input13);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input14);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input15);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.odo1);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.odo2);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.odo3);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.odo4);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.odo5);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.power_out_status);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.power_voltage);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.battery_voltage);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.battery_percent);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.battery_level);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.battery_ischarged);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.memory_type);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.memory_status);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.device_temperature);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.device_uptime);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.status);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.status_duration);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.today_distance);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.today_move_duration);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.today_driving_total);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.today_driving_current);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.today_driving_over4h);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.input);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.mileage);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.geofence_id);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.driver_code);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.toll_station_id);
			handler.AppendLiteral(",");
			handler.AppendFormatted(zdata.driver_info);
			stringBuilder.AppendLine(ref handler);
		}
		return csvBuilder.ToString();
	}
}
