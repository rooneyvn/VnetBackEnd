using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

[BsonIgnoreExtraElements]
public class BC01DataModel : ReportDataModelAbstract
{
	public long device_id { get; set; }

	public DateTime report_date { get; set; }

	public string DateSelected { get; set; } = string.Empty;


	public string vehicleType { get; set; } = string.Empty;


	public string licensePlate { get; set; } = string.Empty;


	public double totalKilometers { get; set; }

	public string startTime { get; set; } = string.Empty;


	public string endTime { get; set; } = string.Empty;


	public TimeSpan totalTravelTime { get; set; }

	public TimeSpan stopTime { get; set; }

	public TimeSpan IgnitionUnlockTime { get; set; }

	public TimeSpan StopIgnitionUnLockTime { get; set; }

	public TimeSpan engineOnTime { get; set; }

	public TimeSpan signalLossTime { get; set; }

	public TimeSpan engineOnStopTime { get; set; }

	public int numberOfStops { get; set; }

	public TimeSpan AirConditioningTime { get; set; }

	public double maximumSpeed { get; set; }

	public double averageSpeed { get; set; }

	public int continuousDrivingViolations { get; set; }

	public int speedingViolations { get; set; }

	public string startLocation { get; set; } = string.Empty;


	public string endLocation { get; set; } = string.Empty;


	public string pathToDetais { get; set; } = string.Empty;


	public string pathToJourney { get; set; } = string.Empty;


	public string pathToRoute { get; set; } = string.Empty;


	public string pathToParking { get; set; } = string.Empty;


	public BC01DataModel()
	{
	}

	public BC01DataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations, bool isDelete = false)
	{
		device_id = device.Id;
		vehicleType = device.TransportType.NameVi;
		licensePlate = device.NumberPlate;
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		try
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			DateSelected = first.timestamp.ToString("dd-MM-yyyy");
			report_date = first.timestamp.Date;
			TimeSpan firstLossTime = first.timestamp - first.timestamp.Date;
			if (firstLossTime > TimeSpan.FromMinutes(15.0))
			{
				signalLossTime += firstLossTime;
			}
			TimeSpan lastLossTime = last.timestamp.Date.AddDays(1.0) - last.timestamp;
			DateTime gmt7Now = DateTime.UtcNow.AddMinutes(420.0);
			if (gmt7Now.Date == last.timestamp.Date)
			{
				lastLossTime = gmt7Now - last.timestamp;
			}
			if (lastLossTime > TimeSpan.FromMinutes(15.0))
			{
				signalLossTime += lastLossTime;
			}
			List<ZData> lstZdataSpeedGreaterZero = new List<ZData>();
			List<ZData> listZdataSpeedZero = new List<ZData>();
			bool needToPack = false;
			bool isReset = false;
			int findex = zdatas.FindIndex((ZData a) => a.speed > 0.0);
			if (findex > 0)
			{
				startTime = zdatas[findex].timestamp.ToString("HH:mm:ss");
			}
			else
			{
				startTime = zdatas[0].timestamp.ToString("HH:mm:ss");
			}
			int eindex = zdatas.FindLastIndex((ZData a) => a.speed > 0.0);
			if (zdatas.Count > eindex + 1)
			{
				endTime = zdatas[eindex + 1].timestamp.ToString("HH:mm:ss");
			}
			else
			{
				endTime = zdatas.Last().timestamp.ToString("HH:mm:ss");
			}
			maximumSpeed = zdatas.Max((ZData a) => a.speed);
			Dictionary<DateTime, List<ZData>> overLists = ReportUtils.GetListDataOverSpeed(zdatas, device.TransportType.MaxSpeed);
			speedingViolations = overLists.Count;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (i < zdatas.Count - 1)
				{
					double distance_coefficient = (isDelete ? device.ParamDistance : ((zdata.param_distance == 0.0) ? device.ParamDistance : zdata.param_distance));
					ZData zdata_next = zdatas[i + 1];
					TimeSpan difTime3 = zdata_next.timestamp - zdata.timestamp;
					if (difTime3 > TimeSpan.FromMinutes(15.0))
					{
						signalLossTime += difTime3;
					}
					if (zdata.speed > 0.0)
					{
						totalTravelTime += difTime3;
					}
					if (zdata.speed == 0.0)
					{
						stopTime += difTime3;
					}
					if (zdata.input == 1)
					{
						IgnitionUnlockTime += difTime3;
					}
					if (zdata.speed == 0.0 && zdata.input == 1)
					{
						StopIgnitionUnLockTime += difTime3;
					}
					if (zdata.input10 == 1)
					{
						engineOnTime += difTime3;
					}
					if (zdata.input10 == 1 && zdata.speed == 0.0)
					{
						engineOnStopTime += difTime3;
					}
					double distance2 = MF.CalcDistance(zdata_next.latitude, zdata_next.longitude, zdata.latitude, zdata.longitude);
					double speed = distance2 / (difTime3.TotalSeconds / 3600.0);
					if (speed < Constants.MAX_ACTUAL_SPEED && difTime3 <= TimeSpan.FromMinutes(15.0))
					{
						totalKilometers += distance2 * distance_coefficient;
					}
					if (zdata.speed > 0.0 && zdata_next.speed == 0.0)
					{
						numberOfStops++;
					}
					if (zdata.input11 == 1)
					{
						AirConditioningTime += difTime3;
					}
				}
				if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					if (lstZdataSpeedGreaterZero.Count != 0 && lstZdataSpeedGreaterZero.First().driver_code != zdata.driver_code)
					{
						needToPack = true;
						isReset = true;
					}
					lstZdataSpeedGreaterZero.Add(zdata);
					if (listZdataSpeedZero.Count != 0)
					{
						if (lstZdataSpeedGreaterZero.Count != 0)
						{
							listZdataSpeedZero.Add(zdata);
							long difTime2 = listZdataSpeedZero.Last().timestamp_utc - listZdataSpeedZero.First().timestamp_utc;
							if (difTime2 > Constants.TIME_CHECK_MOVING)
							{
								lstZdataSpeedGreaterZero.RemoveAt(lstZdataSpeedGreaterZero.Count - 1);
								lstZdataSpeedGreaterZero.Add(listZdataSpeedZero.First());
								needToPack = true;
								isReset = true;
							}
						}
						listZdataSpeedZero.Clear();
					}
				}
				else if (lstZdataSpeedGreaterZero.Count > 0)
				{
					ZData lastZdataSpeedGreaterZero = lstZdataSpeedGreaterZero.Last();
					double distance = MF.CalcDistance(zdata.latitude, zdata.longitude, lastZdataSpeedGreaterZero.latitude, lastZdataSpeedGreaterZero.longitude);
					if (distance > Constants.DISTANCE_FOR_DRIVING)
					{
						lstZdataSpeedGreaterZero.Add(zdata);
					}
					else
					{
						listZdataSpeedZero.Add(zdata);
					}
				}
				if (i < zdatas.Count - 1)
				{
					TimeSpan difTime = zdatas[i + 1].timestamp - zdata.timestamp;
					if (difTime > TimeSpan.FromMinutes(15.0))
					{
						needToPack = true;
					}
				}
				if (!needToPack && i != zdatas.Count - 1)
				{
					continue;
				}
				if (lstZdataSpeedGreaterZero.Count > 0)
				{
					long totalTime = lstZdataSpeedGreaterZero.Last().timestamp_utc - lstZdataSpeedGreaterZero.First().timestamp_utc;
					if (totalTime > Constants.TIME_DRIVING_CONTINUE_4H && lstZdataSpeedGreaterZero.Count > 1)
					{
						continuousDrivingViolations++;
					}
				}
				lstZdataSpeedGreaterZero.Clear();
				listZdataSpeedZero.Clear();
				if (isReset)
				{
					lstZdataSpeedGreaterZero.Add(zdata);
					isReset = false;
				}
				needToPack = false;
			}
			List<ZData> x = zdatas.Where((ZData a) => a.speed > 0.0).ToList();
			if (x.Count == 0)
			{
				averageSpeed = 0.0;
			}
			else
			{
				averageSpeed = x.Average((ZData a) => a.speed);
			}
			startLocation = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			endLocation = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			pathToDetais = string.Format("/{0}/{1}", device.Id, "vehicleDetails");
			pathToJourney = string.Format("/{0}/{1}", device.Id, "vehicleJourney");
			pathToRoute = string.Format("/{0}/{1}", device.Id, "vehicleRoute");
			pathToParking = string.Format("/{0}/{1}", device.Id, "vehicleParking");
			setValid(valid: true);
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC01DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}

	public static long DeleteFromToForDevices(IEnumerable<long> deviceIds, DateTime from, DateTime to)
	{
		IList<long> idList = (deviceIds as IList<long>) ?? deviceIds.ToList();
		if (idList.Count == 0)
		{
			return 0L;
		}
		IMongoCollection<BC01DataModel> bc01_collection = Program.mongoDb.GetCollection<BC01DataModel>("tbl_bc01_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC01DataModel> filter = Builders<BC01DataModel>.Filter.And(new FilterDefinition<BC01DataModel>[3]
		{
			Builders<BC01DataModel>.Filter.In<long>((Expression<Func<BC01DataModel, long>>)((BC01DataModel a) => a.device_id), (IEnumerable<long>)idList),
			Builders<BC01DataModel>.Filter.Gte<DateTime>((Expression<Func<BC01DataModel, DateTime>>)((BC01DataModel a) => a.report_date), from),
			Builders<BC01DataModel>.Filter.Lt<DateTime>((Expression<Func<BC01DataModel, DateTime>>)((BC01DataModel a) => a.report_date), to)
		});
		return bc01_collection.DeleteMany(filter, default(CancellationToken)).DeletedCount;
	}

	public static Dictionary<string, BC01DataModel> GetFromToByDevice(DeviceInfo device, DateTime from, DateTime to)
	{
		Dictionary<string, BC01DataModel> reports = new Dictionary<string, BC01DataModel>();
		IMongoCollection<BC01DataModel> bc01_collection = Program.mongoDb.GetCollection<BC01DataModel>("tbl_bc01_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC01DataModel> filter = Builders<BC01DataModel>.Filter.And(new FilterDefinition<BC01DataModel>[3]
		{
			Builders<BC01DataModel>.Filter.Eq<long>((Expression<Func<BC01DataModel, long>>)((BC01DataModel a) => a.device_id), device.Id),
			Builders<BC01DataModel>.Filter.Gte<DateTime>((Expression<Func<BC01DataModel, DateTime>>)((BC01DataModel a) => a.report_date), from),
			Builders<BC01DataModel>.Filter.Lt<DateTime>((Expression<Func<BC01DataModel, DateTime>>)((BC01DataModel a) => a.report_date), to)
		});
		List<BC01DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC01DataModel>((IAsyncCursorSource<BC01DataModel>)(object)IMongoCollectionExtensions.Find<BC01DataModel>(bc01_collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC01DataModel report in listReports)
		{
			reports[report.report_date.ToString("dd-MM-yyyy")] = report;
		}
		return reports;
	}

	public static Dictionary<long, Dictionary<DateTime, BC01DataModel>> GetFromTo(DateTime from, DateTime to)
	{
		Dictionary<long, Dictionary<DateTime, BC01DataModel>> reports = new Dictionary<long, Dictionary<DateTime, BC01DataModel>>();
		IMongoCollection<BC01DataModel> bc01_collection = Program.mongoDb.GetCollection<BC01DataModel>("tbl_bc01_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC01DataModel> filter = Builders<BC01DataModel>.Filter.And(new FilterDefinition<BC01DataModel>[2]
		{
			Builders<BC01DataModel>.Filter.Gte<DateTime>((Expression<Func<BC01DataModel, DateTime>>)((BC01DataModel a) => a.report_date), from.Date),
			Builders<BC01DataModel>.Filter.Lt<DateTime>((Expression<Func<BC01DataModel, DateTime>>)((BC01DataModel a) => a.report_date), to.Date)
		});
		List<BC01DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC01DataModel>((IAsyncCursorSource<BC01DataModel>)(object)IMongoCollectionExtensions.Find<BC01DataModel>(bc01_collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC01DataModel report in listReports)
		{
			if (!reports.ContainsKey(report.device_id))
			{
				reports[report.device_id] = new Dictionary<DateTime, BC01DataModel>();
			}
			reports[report.device_id][report.report_date] = report;
		}
		return reports;
	}
}
