using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

[BsonIgnoreExtraElements]
public class BC03DataModel : ReportDataModelAbstract
{
	public long device_id { get; set; }

	public DateTime report_date { get; set; }

	public string date { get; set; } = string.Empty;


	public string licensePlate { get; set; } = string.Empty;


	public TimeSpan TotalMovingTime { get; set; }

	public double TotalDistance { get; set; }

	public double FuelConsumptionStandard { get; set; }

	public double MaxSpeed { get; set; }

	public double AverageSpeed { get; set; }

	public TimeSpan TotalStoppedTime { get; set; }

	public string MovingStartTime { get; set; }

	public string StoppingEndTime { get; set; }

	public TimeSpan GpsSignalLossTime { get; set; }

	public TimeSpan GprsSignalLossTime { get; set; }

	public TimeSpan IgnitionUnlockTime { get; set; }

	public TimeSpan EngineStartTime { get; set; }

	public TimeSpan AirConditioningTime { get; set; }

	public TimeSpan DoorOpenTime { get; set; }

	public TimeSpan BenOpenTime { get; set; }

	public double TotalFuelConsumption { get; set; }

	public TimeSpan EngineOnStoppedTime { get; set; }

	public int EngineOnStopCount { get; set; }

	public BC03DataModel()
	{
	}

	public BC03DataModel(DeviceInfo device, List<ZData> zdatas, List<FuelChangeData> fuelChanges, List<Sensor> sensors, bool isDelete = false)
	{
		device_id = device.Id;
		licensePlate = device.NumberPlate;
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			report_date = first.timestamp.Date;
			date = report_date.ToString("yyyy-MM-dd");
			TimeSpan firstLossTime = first.timestamp - first.timestamp.Date;
			if (firstLossTime > TimeSpan.FromMinutes(15.0))
			{
				GprsSignalLossTime += firstLossTime;
			}
			TimeSpan lastLossTime = last.timestamp.Date.AddDays(1.0) - last.timestamp;
			DateTime gmt7Now = DateTime.UtcNow.AddMinutes(420.0);
			if (gmt7Now.Date == last.timestamp.Date)
			{
				lastLossTime = gmt7Now - last.timestamp;
			}
			if (lastLossTime > TimeSpan.FromMinutes(15.0))
			{
				GprsSignalLossTime += lastLossTime;
			}
			int findex = zdatas.FindIndex((ZData a) => a.speed > 0.0);
			if (findex > 0)
			{
				first = zdatas[findex];
			}
			MovingStartTime = first.timestamp.ToString("HH:mm:ss");
			int eindex = zdatas.FindLastIndex((ZData a) => a.speed > 0.0);
			if (zdatas.Count > eindex + 1)
			{
				last = zdatas[eindex + 1];
			}
			StoppingEndTime = last.timestamp.ToString("HH:mm:ss");
			MaxSpeed = zdatas.Max((ZData a) => a.speed);
			AverageSpeed = zdatas.Average((ZData a) => a.speed);
			double fuelAdded = 0.0;
			double fuelUsed = 0.0;
			double totalRefuelAmount = 0.0;
			double totalDrainFuelAmount = 0.0;
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				ZData zdata_next = zdatas[i + 1];
				TimeSpan difTime = zdata_next.timestamp - zdata.timestamp;
				double distance_coefficient = (isDelete ? device.ParamDistance : ((zdata.param_distance == 0.0) ? device.ParamDistance : zdata.param_distance));
				if (difTime > TimeSpan.FromMinutes(15.0))
				{
					GprsSignalLossTime += difTime;
				}
				if (zdata.satellites == 0 || zdata.satellites == 255)
				{
					GpsSignalLossTime += difTime;
				}
				double distance = MF.CalcDistance(zdata_next.latitude, zdata_next.longitude, zdata.latitude, zdata.longitude);
				double speed = distance / (difTime.TotalSeconds / 3600.0);
				if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
				{
					TotalDistance += distance * distance_coefficient;
				}
				if (zdata.speed > 0.0)
				{
					TotalMovingTime += difTime;
				}
				if (zdata.speed == 0.0)
				{
					TotalStoppedTime += difTime;
				}
				if (zdata.input == 1)
				{
					IgnitionUnlockTime += difTime;
				}
				if (zdata.input10 == 1)
				{
					EngineStartTime += difTime;
				}
				if (zdata.input11 == 1)
				{
					AirConditioningTime += difTime;
				}
				if (zdata.input12 == 1)
				{
					BenOpenTime += difTime;
				}
				if (zdata.input13 == 1)
				{
					DoorOpenTime += difTime;
				}
				if (zdata.input10 == 1 && zdata.speed == 0.0)
				{
					EngineOnStoppedTime += difTime;
				}
				if (zdata_next.input10 == 1 && zdata_next.speed == 0.0 && (zdata.input10 == 0 || zdata.speed > 0.0))
				{
					EngineOnStopCount++;
				}
			}
			if (sensors.Count > 0)
			{
				double startFuel = MF.GetFuelByLinearInterpolation(first, sensors[0]);
				double endFuel = MF.GetFuelByLinearInterpolation(last, sensors[0]);
				totalRefuelAmount = fuelChanges.Where((FuelChangeData x) => x.ChangeFuelNumber > 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				totalDrainFuelAmount = fuelChanges.Where((FuelChangeData x) => x.ChangeFuelNumber < 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				TotalFuelConsumption = startFuel - endFuel + (totalRefuelAmount - Math.Abs(totalDrainFuelAmount));
				TotalFuelConsumption = ((TotalFuelConsumption < 0.0) ? 0.0 : TotalFuelConsumption);
			}
			if (TotalDistance > 1.0)
			{
				FuelConsumptionStandard = TotalFuelConsumption / TotalDistance * 100.0;
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC03DataModel() for deviceId " + device.Id + " error " + ex.Message);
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
		IMongoCollection<BC03DataModel> bc03_collection = Program.mongoDb.GetCollection<BC03DataModel>("tbl_bc03_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC03DataModel> filter = Builders<BC03DataModel>.Filter.And(new FilterDefinition<BC03DataModel>[3]
		{
			Builders<BC03DataModel>.Filter.In<long>((Expression<Func<BC03DataModel, long>>)((BC03DataModel a) => a.device_id), (IEnumerable<long>)idList),
			Builders<BC03DataModel>.Filter.Gte<DateTime>((Expression<Func<BC03DataModel, DateTime>>)((BC03DataModel a) => a.report_date), from.Date),
			Builders<BC03DataModel>.Filter.Lt<DateTime>((Expression<Func<BC03DataModel, DateTime>>)((BC03DataModel a) => a.report_date), to.AddSeconds(1.0).Date)
		});
		return bc03_collection.DeleteMany(filter, default(CancellationToken)).DeletedCount;
	}

	public static Dictionary<DateTime, BC03DataModel> GetFromToByDevice(DeviceInfo device, DateTime from, DateTime to)
	{
		DateTime nowDate = DateTime.UtcNow.AddHours(7.0).Date;
		Dictionary<DateTime, BC03DataModel> reports = new Dictionary<DateTime, BC03DataModel>();
		IMongoCollection<BC03DataModel> bc03_collection = Program.mongoDb.GetCollection<BC03DataModel>("tbl_bc03_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC03DataModel> filter = Builders<BC03DataModel>.Filter.And(new FilterDefinition<BC03DataModel>[3]
		{
			Builders<BC03DataModel>.Filter.Eq<long>((Expression<Func<BC03DataModel, long>>)((BC03DataModel a) => a.device_id), device.Id),
			Builders<BC03DataModel>.Filter.Gte<DateTime>((Expression<Func<BC03DataModel, DateTime>>)((BC03DataModel a) => a.report_date), from.Date),
			Builders<BC03DataModel>.Filter.Lt<DateTime>((Expression<Func<BC03DataModel, DateTime>>)((BC03DataModel a) => a.report_date), to.AddSeconds(1.0).Date)
		});
		List<BC03DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC03DataModel>((IAsyncCursorSource<BC03DataModel>)(object)IMongoCollectionExtensions.Find<BC03DataModel>(bc03_collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC03DataModel report in listReports)
		{
			reports[report.report_date] = report;
		}
		return reports;
	}

	public static Dictionary<long, Dictionary<DateTime, BC03DataModel>> GetFromTo(DateTime from, DateTime to)
	{
		Dictionary<long, Dictionary<DateTime, BC03DataModel>> reports = new Dictionary<long, Dictionary<DateTime, BC03DataModel>>();
		IMongoCollection<BC03DataModel> bc01_collection = Program.mongoDb.GetCollection<BC03DataModel>("tbl_bc03_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC03DataModel> filter = Builders<BC03DataModel>.Filter.And(new FilterDefinition<BC03DataModel>[2]
		{
			Builders<BC03DataModel>.Filter.Gte<DateTime>((Expression<Func<BC03DataModel, DateTime>>)((BC03DataModel a) => a.report_date), from.Date),
			Builders<BC03DataModel>.Filter.Lt<DateTime>((Expression<Func<BC03DataModel, DateTime>>)((BC03DataModel a) => a.report_date), to.AddSeconds(1.0).Date)
		});
		List<BC03DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC03DataModel>((IAsyncCursorSource<BC03DataModel>)(object)IMongoCollectionExtensions.Find<BC03DataModel>(bc01_collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC03DataModel report in listReports)
		{
			if (!reports.ContainsKey(report.device_id))
			{
				reports[report.device_id] = new Dictionary<DateTime, BC03DataModel>();
			}
			reports[report.device_id][report.report_date] = report;
		}
		return reports;
	}
}
