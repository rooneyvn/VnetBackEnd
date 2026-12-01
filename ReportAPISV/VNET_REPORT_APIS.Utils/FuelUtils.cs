using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Dao;
using VNET_REPORT_APIS.Models;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.ReportModel;

namespace VNET_REPORT_APIS.Utils;

public class FuelUtils
{
	public static List<FuelChangeData> ProcessFuelChangeData(List<ZData> zdatas, Sensor sensor, List<VitriotoLocation> locations)
	{
		List<FuelChangeData> rs = new List<FuelChangeData>();
		List<ZData> lstFuelChange = new List<ZData>();
		bool needToPack = false;
		int status = 0;
		ZData recentValueForNoDataFuel = null;
		for (int i = 0; i < zdatas.Count - 1; i++)
		{
			ZData zdata = zdatas[i];
			ZData zdataNext = zdatas[i + 1];
			int fuel = MF.getInput(zdata, sensor.ParameterInput);
			int nexFuel = MF.getInput(zdataNext, sensor.ParameterInput);
			if (status != 0)
			{
				lstFuelChange.Add(zdata);
				if (zdata.speed > (double)Constants.MIN_SPEED_FOR_FINISH_FUEL_CHANGE && lstFuelChange.Count > 1)
				{
					needToPack = true;
				}
			}
			else if (zdata.speed == 0.0 && zdataNext.speed == 0.0 && zdata.satellites != 0 && zdataNext.satellites != 0)
			{
				if (nexFuel - fuel > 0)
				{
					status = 1;
				}
				else if (fuel - nexFuel > 0)
				{
					status = 2;
				}
				lstFuelChange.Add(zdata);
			}
			else
			{
				if (nexFuel - fuel < sensor.MaxValue && fuel - nexFuel < sensor.MinValue)
				{
					lstFuelChange.Clear();
					continue;
				}
				lstFuelChange.Add(zdata);
				status = ((nexFuel - fuel >= sensor.MaxValue) ? 1 : 2);
			}
			if (lstFuelChange.Count > 0 && !needToPack)
			{
				ZData first2 = lstFuelChange.First();
				if (zdata.timestamp_utc - first2.timestamp_utc > Constants.MIN_TIME_COUNT_CHANGE_FUEL)
				{
					if (i < zdatas.Count - 1)
					{
						if (zdataNext.speed == 0.0)
						{
							if ((status != 1 || nexFuel - fuel <= 0) && (status != 2 || nexFuel - fuel >= 0))
							{
								needToPack = true;
							}
						}
						else
						{
							needToPack = true;
						}
					}
					else
					{
						needToPack = true;
					}
				}
			}
			if (!needToPack)
			{
				continue;
			}
			ZData first = lstFuelChange.First();
			ZData last = lstFuelChange.Last();
			if (lstFuelChange.Count > 1 && (MF.GetFuelByLinearInterpolation(zdata, sensor) - MF.GetFuelByLinearInterpolation(first, sensor) >= sensor.LimitIncrease || MF.GetFuelByLinearInterpolation(first, sensor) - MF.GetFuelByLinearInterpolation(zdata, sensor) >= sensor.LimitDecrease))
			{
				rs.Add(new FuelChangeData(lstFuelChange, sensor, locations));
			}
			needToPack = false;
			lstFuelChange.Clear();
			status = 0;
			if (zdata.speed == 0.0 && zdataNext.speed == 0.0 && zdata.satellites != 0 && zdataNext.satellites != 0)
			{
				if (nexFuel - fuel > 0)
				{
					status = 1;
				}
				else if (fuel - nexFuel > 0)
				{
					status = 2;
				}
				lstFuelChange.Add(zdata);
			}
			else if ((double)(nexFuel - fuel) >= sensor.LimitIncrease || (double)(fuel - nexFuel) >= sensor.LimitDecrease)
			{
				lstFuelChange.Add(zdata);
				status = ((nexFuel - fuel >= sensor.MaxValue) ? 1 : 2);
			}
		}
		if (lstFuelChange.Count > 0)
		{
			ZData lastZdata = zdatas.Last();
			if (lstFuelChange.Count > 1)
			{
				ZData first3 = lstFuelChange.First();
				ZData last2 = lstFuelChange.Last();
				if (MF.GetFuelByLinearInterpolation(last2, sensor) - MF.GetFuelByLinearInterpolation(first3, sensor) >= sensor.LimitIncrease || MF.GetFuelByLinearInterpolation(first3, sensor) - MF.GetFuelByLinearInterpolation(last2, sensor) >= sensor.LimitDecrease)
				{
					rs.Add(new FuelChangeData(lstFuelChange, sensor, locations));
				}
				else if (MF.GetFuelByLinearInterpolation(lastZdata, sensor) - MF.GetFuelByLinearInterpolation(first3, sensor) >= sensor.LimitIncrease || MF.GetFuelByLinearInterpolation(first3, sensor) - MF.GetFuelByLinearInterpolation(lastZdata, sensor) >= sensor.LimitDecrease)
				{
					rs.Add(new FuelChangeData(lstFuelChange, sensor, locations));
				}
			}
		}
		return rs;
	}

	public static List<ZData> ProcessNullValueFuel(List<ZData> zdatas, Sensor sensor, DateTime from, DateTime to)
	{
		List<ZData> result = new List<ZData>();
		if (zdatas.Count > 0)
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			if (MF.getInput(first, sensor.ParameterInput) == 0)
			{
				for (int k = 1; k < zdatas.Count; k++)
				{
					ZData zdata3 = zdatas[k];
					if (MF.getInput(zdata3, sensor.ParameterInput) != 0)
					{
						MF.setInput(zdatas[0], zdata3, sensor.ParameterInput);
						break;
					}
				}
			}
			if (MF.getInput(last, sensor.ParameterInput) == 0)
			{
				for (int j = zdatas.Count - 2; j >= 0; j--)
				{
					ZData zdata2 = zdatas[j];
					if (MF.getInput(zdata2, sensor.ParameterInput) != 0)
					{
						MF.setInput(zdatas[zdatas.Count - 1], zdata2, sensor.ParameterInput);
						break;
					}
				}
			}
			zdatas[0] = getCurrentFuelValue(zdatas[0], sensor, from.AddDays(-1.0), from);
			zdatas[zdatas.Count - 1] = getCurrentFuelValue(zdatas[zdatas.Count - 1], sensor, from.AddDays(-1.0), from);
			bool isNullValue = false;
			double currentValue = 0.0;
			ZData updateZdata = new ZData();
			foreach (ZData zdata in zdatas)
			{
				int value = MF.getInput(zdata, sensor.ParameterInput);
				result.Add(zdata);
				if (value == 0)
				{
					isNullValue = true;
				}
				else
				{
					currentValue = value;
					updateZdata = zdata;
				}
				if (!isNullValue || !(currentValue > 0.0))
				{
					continue;
				}
				for (int i = 0; i < result.Count; i++)
				{
					if (MF.getInput(result[i], sensor.ParameterInput) == 0)
					{
						MF.setInput(result[i], updateZdata, sensor.ParameterInput);
					}
				}
				isNullValue = false;
			}
		}
		return result;
	}

	public static ZData getCurrentFuelValue(ZData zdata, Sensor sensor, DateTime from, DateTime to)
	{
		if (MF.getInput(zdata, sensor.ParameterInput) == 0)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(zdata.device_id, from, to);
			for (int i = zdatas.Count - 1; i >= 0; i--)
			{
				ZData zdataInput = zdatas[i];
				int fuel = MF.getInput(zdataInput, sensor.ParameterInput);
				if ((double)fuel != 0.0 && (double)fuel != 1.0)
				{
					MF.setInput(zdata, zdataInput, sensor.ParameterInput);
					break;
				}
			}
		}
		return zdata;
	}
}
