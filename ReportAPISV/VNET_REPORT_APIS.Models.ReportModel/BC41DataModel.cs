using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC41DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string LicensePlate { get; set; }

	public int TotalOverSpeed5To10 { get; set; }

	public int TotalOverSpeed10To20 { get; set; }

	public int TotalOverSpeed20To35 { get; set; }

	public int TotalOverSpeedAbove35 { get; set; }

	public long TotalOverSpeed { get; set; }

	public double TotalOverSpeedAbove1000KM { get; set; }

	public double TotalDistance { get; set; }

	public int TotalTravelViolation { get; set; }

	public double PercentVehicleViolation { get; set; }

	public int TotalDrivingContinueOver4h { get; set; }

	public int TotalDrivingOver10h { get; set; }

	public double PercentViolationPerOperation { get; set; }

	public string Note { get; set; } = string.Empty;


	public BC41DataModel(DeviceInfo device, Dictionary<string, List<ZData>> dateZdatas, int number)
	{
		if (dateZdatas.Count == 0)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			No = number;
			LicensePlate = device.NumberPlate;
			setValid(valid: true);
			Dictionary<string, int> dateOperation = new Dictionary<string, int>();
			Dictionary<string, int> dateViolation = new Dictionary<string, int>();
			foreach (KeyValuePair<string, List<ZData>> dateZdata in dateZdatas)
			{
				dateZdata.Deconstruct(out var key, out var value);
				string date = key;
				List<ZData> zdatas = value;
				List<ZData> listZdataOverSpeed = new List<ZData>();
				List<ZData> listZdataSpeedGteZeroDrivingContinue4h = new List<ZData>();
				List<ZData> listZdataSpeedGteZeroDriving10h = new List<ZData>();
				List<ZData> listZdataZeroSpeed = new List<ZData>();
				double distanceOperation = 0.0;
				bool needToPack = false;
				bool needToOverPack = false;
				bool needToDriving10h = false;
				bool isReset = false;
				List<List<ZData>> deviceData = new List<List<ZData>>();
				if (zdatas.Count <= 1)
				{
					continue;
				}
				if (!dateOperation.ContainsKey(date))
				{
					dateOperation.Add(date, 0);
				}
				for (int i = 0; i < zdatas.Count; i++)
				{
					ZData zdata = zdatas[i];
					if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
					{
						listZdataSpeedGteZeroDrivingContinue4h.Add(zdata);
						listZdataSpeedGteZeroDriving10h.Add(zdata);
						if (listZdataZeroSpeed.Count != 0)
						{
							if (listZdataSpeedGteZeroDrivingContinue4h.Count != 0)
							{
								listZdataZeroSpeed.Add(zdata);
								long difTime4 = listZdataZeroSpeed.Last().timestamp_utc - listZdataZeroSpeed.First().timestamp_utc;
								if (difTime4 > Constants.TIME_CHECK_MOVING)
								{
									listZdataSpeedGteZeroDrivingContinue4h.RemoveAt(listZdataSpeedGteZeroDrivingContinue4h.Count - 1);
									listZdataSpeedGteZeroDrivingContinue4h.Add(listZdataZeroSpeed.First());
									needToPack = true;
									isReset = true;
								}
							}
							listZdataZeroSpeed.Clear();
						}
						if (zdata.speed > (double)device.TransportType.MaxSpeed)
						{
							listZdataOverSpeed.Add(zdata);
						}
						else if (listZdataOverSpeed.Count > 0)
						{
							TimeSpan difTime3 = listZdataOverSpeed.Last().timestamp - listZdataOverSpeed.First().timestamp;
							if (difTime3 > TimeSpan.FromSeconds(Constants.TIME_CHECK_OVER_SPEED))
							{
								needToOverPack = true;
							}
						}
					}
					else
					{
						if (listZdataSpeedGteZeroDriving10h.Count > 0 && zdata.speed == 0.0)
						{
							listZdataSpeedGteZeroDriving10h.Add(zdata);
							needToDriving10h = true;
						}
						if (listZdataSpeedGteZeroDrivingContinue4h.Count > 0)
						{
							ZData last = listZdataSpeedGteZeroDrivingContinue4h.Last();
							double distance = MF.CalcDistance(zdata.latitude, zdata.longitude, last.latitude, last.longitude);
							if (distance > Constants.DISTANCE_FOR_DRIVING)
							{
								listZdataSpeedGteZeroDrivingContinue4h.Add(zdata);
							}
							else
							{
								listZdataZeroSpeed.Add(zdata);
							}
						}
					}
					if (i < zdatas.Count - 1)
					{
						TimeSpan difTime2 = zdatas[i + 1].timestamp - zdata.timestamp;
						if (difTime2 > TimeSpan.FromMinutes(15.0))
						{
							needToPack = true;
						}
					}
					if (needToOverPack || i == zdatas.Count - 1)
					{
						if (listZdataOverSpeed.Count > 0)
						{
							double avgSpeed = listZdataOverSpeed.Sum((ZData data) => data.speed) / (double)listZdataOverSpeed.Count;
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
							if (!dateViolation.ContainsKey(date))
							{
								dateViolation.Add(date, 0);
							}
							TotalOverSpeed += listZdataOverSpeed.Last().timestamp_utc - listZdataOverSpeed.First().timestamp_utc;
						}
						needToOverPack = false;
						listZdataOverSpeed.Clear();
					}
					if (needToPack || i == zdatas.Count - 1)
					{
						if (listZdataSpeedGteZeroDrivingContinue4h.Count > 0)
						{
							ZData first = listZdataSpeedGteZeroDrivingContinue4h.First();
							long difTime = listZdataSpeedGteZeroDrivingContinue4h.Last().timestamp_utc - first.timestamp_utc;
							if (difTime > Constants.TIME_DRIVING_CONTINUE_4H)
							{
								TotalDrivingContinueOver4h++;
								if (!dateViolation.ContainsKey(date))
								{
									dateViolation.Add(date, 0);
								}
							}
						}
						listZdataOverSpeed.Clear();
						listZdataSpeedGteZeroDrivingContinue4h.Clear();
						if (isReset)
						{
							listZdataSpeedGteZeroDrivingContinue4h.Add(zdata);
							isReset = false;
						}
						needToPack = false;
					}
					if (needToDriving10h || i == zdatas.Count - 1)
					{
						if (listZdataSpeedGteZeroDriving10h.Count > 0)
						{
							deviceData.Add(new List<ZData>(listZdataSpeedGteZeroDriving10h));
						}
						listZdataSpeedGteZeroDriving10h.Clear();
						needToDriving10h = false;
					}
				}
				long timeDrivingNotContinue = 0L;
				foreach (List<ZData> item in deviceData)
				{
					timeDrivingNotContinue += item.Last().timestamp_utc - item.First().timestamp_utc;
					distanceOperation += MF.CalcTotalDistance(item, device.ParamDistance);
				}
				if (timeDrivingNotContinue > Constants.TIME_DRIVING_10H)
				{
					TotalDrivingOver10h++;
					if (!dateViolation.ContainsKey(date))
					{
						dateViolation.Add(date, 0);
					}
				}
				if (distanceOperation > (double)Constants.LIMIT_DISTANCE_MOVING_DEFAULT)
				{
					TotalTravelViolation++;
				}
				TotalDistance += distanceOperation;
			}
			TotalOverSpeed = TotalOverSpeed5To10 + TotalOverSpeed10To20 + TotalOverSpeed20To35 + TotalOverSpeedAbove35;
			TotalOverSpeedAbove1000KM = (double)TotalOverSpeed * TotalDistance / 1000.0;
			if (dateOperation.Count > 0)
			{
				PercentViolationPerOperation = (double)dateViolation.Count / (double)dateOperation.Count;
				PercentVehicleViolation = (double)TotalTravelViolation / (double)dateOperation.Count;
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC41DataModel() for deviceId error " + ex.Message);
			setValid(valid: false);
		}
	}
}
