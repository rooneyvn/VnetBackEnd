using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace VNET_REPORT_APIS.Models.ReportModel;

[BsonIgnoreExtraElements]
public class BC25DataModel : ReportDataModelAbstract
{
	[BsonIgnoreIfDefault]
	public int No { get; set; }

	[BsonIgnoreIfDefault]
	public string SensorName { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public int TotalCapacity { get; set; }

	[BsonIgnoreIfDefault]
	public string StartDateTime { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public string StartAddress { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public double StartFuel { get; set; }

	[BsonIgnoreIfDefault]
	public string EndDateTime { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public string EndAddress { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public double EndFuel { get; set; }

	[BsonIgnoreIfDefault]
	public double ChangeFuelNumber { get; set; }

	[BsonIgnoreIfDefault]
	public string LinkRouter { get; set; } = string.Empty;


	[BsonIgnoreIfDefault]
	public string LinkChart { get; set; } = string.Empty;


	public DateTime report_timestamp { get; set; }

	public long device_id { get; set; }

	[BsonIgnoreIfDefault]
	public long sensor_id { get; set; }

	public BC25DataModel(long device_id, DateTime report_timestamp)
	{
		this.device_id = device_id;
		this.report_timestamp = report_timestamp;
		sensor_id = 0L;
	}

	public BC25DataModel(FuelChangeData data, Sensor sensor, int Number, DeviceInfo device)
	{
		device_id = device.Id;
		report_timestamp = DateTime.ParseExact(data.StartTime, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
		No = Number;
		TotalCapacity = sensor.MaxValue;
		sensor_id = sensor.Id;
		SensorName = sensor.Name;
		StartDateTime = data.StartTime;
		StartAddress = data.StartAddress;
		StartFuel = data.StartFuelNumber;
		EndDateTime = data.EndTime;
		EndAddress = data.EndAddress;
		EndFuel = data.EndFuelNumber;
		ChangeFuelNumber = data.ChangeFuelNumber;
	}

	public static long DeleteFromToForDevices(IEnumerable<long> deviceIds, DateTime from, DateTime to)
	{
		IList<long> idList = (deviceIds as IList<long>) ?? deviceIds.ToList();
		if (idList.Count == 0)
		{
			return 0L;
		}
		IMongoCollection<BC25DataModel> collection = Program.mongoDb.GetCollection<BC25DataModel>("tbl_bc25_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC25DataModel> filter = Builders<BC25DataModel>.Filter.And(new FilterDefinition<BC25DataModel>[3]
		{
			Builders<BC25DataModel>.Filter.In<long>((Expression<Func<BC25DataModel, long>>)((BC25DataModel a) => a.device_id), (IEnumerable<long>)idList),
			Builders<BC25DataModel>.Filter.Gte<DateTime>((Expression<Func<BC25DataModel, DateTime>>)((BC25DataModel a) => a.report_timestamp), from),
			Builders<BC25DataModel>.Filter.Lt<DateTime>((Expression<Func<BC25DataModel, DateTime>>)((BC25DataModel a) => a.report_timestamp), to)
		});
		return collection.DeleteMany(filter, default(CancellationToken)).DeletedCount;
	}

	public static Dictionary<DateTime, BC25DataModel> GetFromToByDevice(DeviceInfo device, DateTime from, DateTime to)
	{
		Dictionary<DateTime, BC25DataModel> reports = new Dictionary<DateTime, BC25DataModel>();
		IMongoCollection<BC25DataModel> collection = Program.mongoDb.GetCollection<BC25DataModel>("tbl_bc25_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC25DataModel> filter = Builders<BC25DataModel>.Filter.And(new FilterDefinition<BC25DataModel>[4]
		{
			Builders<BC25DataModel>.Filter.Eq<long>((Expression<Func<BC25DataModel, long>>)((BC25DataModel a) => a.device_id), device.Id),
			Builders<BC25DataModel>.Filter.Ne<long>((Expression<Func<BC25DataModel, long>>)((BC25DataModel a) => a.sensor_id), 0L),
			Builders<BC25DataModel>.Filter.Gte<DateTime>((Expression<Func<BC25DataModel, DateTime>>)((BC25DataModel a) => a.report_timestamp), from),
			Builders<BC25DataModel>.Filter.Lt<DateTime>((Expression<Func<BC25DataModel, DateTime>>)((BC25DataModel a) => a.report_timestamp), to)
		});
		List<BC25DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC25DataModel>((IAsyncCursorSource<BC25DataModel>)(object)IMongoCollectionExtensions.Find<BC25DataModel>(collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC25DataModel report in listReports)
		{
			reports[report.report_timestamp] = report;
		}
		return reports;
	}

	public static Dictionary<string, List<BC25DataModel>> GetFromToByDeviceAsDateDict(DeviceInfo device, DateTime from, DateTime to)
	{
		Dictionary<string, List<BC25DataModel>> reports = new Dictionary<string, List<BC25DataModel>>();
		IMongoCollection<BC25DataModel> collection = Program.mongoDb.GetCollection<BC25DataModel>("tbl_bc25_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC25DataModel> filter = Builders<BC25DataModel>.Filter.And(new FilterDefinition<BC25DataModel>[4]
		{
			Builders<BC25DataModel>.Filter.Eq<long>((Expression<Func<BC25DataModel, long>>)((BC25DataModel a) => a.device_id), device.Id),
			Builders<BC25DataModel>.Filter.Ne<long>((Expression<Func<BC25DataModel, long>>)((BC25DataModel a) => a.sensor_id), 0L),
			Builders<BC25DataModel>.Filter.Gte<DateTime>((Expression<Func<BC25DataModel, DateTime>>)((BC25DataModel a) => a.report_timestamp), from),
			Builders<BC25DataModel>.Filter.Lt<DateTime>((Expression<Func<BC25DataModel, DateTime>>)((BC25DataModel a) => a.report_timestamp), to)
		});
		List<BC25DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC25DataModel>((IAsyncCursorSource<BC25DataModel>)(object)IMongoCollectionExtensions.Find<BC25DataModel>(collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC25DataModel report in listReports)
		{
			string datestr = report.report_timestamp.ToString("yyyy-MM-dd");
			if (!reports.ContainsKey(datestr))
			{
				reports[datestr] = new List<BC25DataModel>();
			}
			reports[datestr].Add(report);
		}
		return reports;
	}

	public static Dictionary<long, Dictionary<string, List<BC25DataModel>>> GetFromTo(DateTime from, DateTime to)
	{
		Dictionary<long, Dictionary<string, List<BC25DataModel>>> reports = new Dictionary<long, Dictionary<string, List<BC25DataModel>>>();
		IMongoCollection<BC25DataModel> collection = Program.mongoDb.GetCollection<BC25DataModel>("tbl_bc25_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC25DataModel> filter = Builders<BC25DataModel>.Filter.And(new FilterDefinition<BC25DataModel>[3]
		{
			Builders<BC25DataModel>.Filter.Ne<long>((Expression<Func<BC25DataModel, long>>)((BC25DataModel a) => a.sensor_id), 0L),
			Builders<BC25DataModel>.Filter.Gte<DateTime>((Expression<Func<BC25DataModel, DateTime>>)((BC25DataModel a) => a.report_timestamp), from.Date),
			Builders<BC25DataModel>.Filter.Lt<DateTime>((Expression<Func<BC25DataModel, DateTime>>)((BC25DataModel a) => a.report_timestamp), to.Date)
		});
		List<BC25DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC25DataModel>((IAsyncCursorSource<BC25DataModel>)(object)IMongoCollectionExtensions.Find<BC25DataModel>(collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC25DataModel report in listReports)
		{
			string datestr = report.report_timestamp.ToString("yyyy-MM-dd");
			if (!reports.ContainsKey(report.device_id))
			{
				reports[report.device_id] = new Dictionary<string, List<BC25DataModel>>();
			}
			if (!reports[report.device_id].ContainsKey(datestr))
			{
				reports[report.device_id][datestr] = new List<BC25DataModel>();
			}
			reports[report.device_id][datestr].Add(report);
		}
		return reports;
	}
}
