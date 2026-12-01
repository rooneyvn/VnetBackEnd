using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using MongoDB.Driver;
using VNET_REPORT_APIS.Models;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.DeviceData;
using VNET_REPORT_APIS.Models.ReportModel;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Dao;

public class MongoCommon
{
	public static void CreateMongoDBCollectionsIfNotExist()
	{
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Expected O, but got Unknown
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Expected O, but got Unknown
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Expected O, but got Unknown
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Expected O, but got Unknown
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		string collectionName = "tbl_bc01_date_reports";
		if (!collectionList.Contains(collectionName))
		{
			Program.mongoDb.CreateCollection(collectionName, (CreateCollectionOptions)null, default(CancellationToken));
			IMongoCollection<BC01DataModel> collection4 = Program.mongoDb.GetCollection<BC01DataModel>(collectionName, (MongoCollectionSettings)null);
			var indexKeysDefinition4 = Builders<BC01DataModel>.IndexKeys
    .Ascending(x => x.device_id)
    .Ascending(x => x.report_date);
			CreateIndexOptions indexOptions4 = new CreateIndexOptions
			{
				Unique = true
			};
			CreateIndexModel<BC01DataModel> indexModel4 = new CreateIndexModel<BC01DataModel>(indexKeysDefinition4, indexOptions4);
			collection4.Indexes.CreateOne(indexModel4, (CreateOneIndexOptions)null, default(CancellationToken));
		}
		collectionName = "tbl_bc03_date_reports";
		if (!collectionList.Contains(collectionName))
		{
			Program.mongoDb.CreateCollection(collectionName, (CreateCollectionOptions)null, default(CancellationToken));
			IMongoCollection<BC03DataModel> collection3 = Program.mongoDb.GetCollection<BC03DataModel>(collectionName, (MongoCollectionSettings)null);
			var indexKeysDefinition3 = Builders<BC03DataModel>.IndexKeys
    .Ascending(x => x.device_id)
    .Ascending(x => x.report_date);
			CreateIndexOptions indexOptions3 = new CreateIndexOptions
			{
				Unique = true
			};
			CreateIndexModel<BC03DataModel> indexModel3 = new CreateIndexModel<BC03DataModel>(indexKeysDefinition3, indexOptions3);
			collection3.Indexes.CreateOne(indexModel3, (CreateOneIndexOptions)null, default(CancellationToken));
		}
		collectionName = "tbl_bc25_date_reports";
		if (!collectionList.Contains(collectionName))
		{
			Program.mongoDb.CreateCollection(collectionName, (CreateCollectionOptions)null, default(CancellationToken));
			IMongoCollection<BC25DataModel> collection2 = Program.mongoDb.GetCollection<BC25DataModel>(collectionName, (MongoCollectionSettings)null);
			var indexKeysDefinition2 = Builders<BC25DataModel>.IndexKeys
    .Ascending(x => x.device_id)
    .Ascending(x => x.report_timestamp)
    .Ascending(x => x.sensor_id);
			CreateIndexOptions indexOptions2 = new CreateIndexOptions
			{
				Unique = true
			};
			CreateIndexModel<BC25DataModel> indexModel2 = new CreateIndexModel<BC25DataModel>(indexKeysDefinition2, indexOptions2);
			collection2.Indexes.CreateOne(indexModel2, (CreateOneIndexOptions)null, default(CancellationToken));
		}
		collectionName = "tbl_bc26_date_reports";
		if (!collectionList.Contains(collectionName))
		{
			Program.mongoDb.CreateCollection(collectionName, (CreateCollectionOptions)null, default(CancellationToken));
			IMongoCollection<BC26DataModel> collection = Program.mongoDb.GetCollection<BC26DataModel>(collectionName, (MongoCollectionSettings)null);
			var indexKeysDefinition = Builders<BC26DataModel>.IndexKeys
    .Ascending(x => x.device_id)
    .Ascending(x => x.report_date);
			CreateIndexOptions indexOptions = new CreateIndexOptions
			{
				Unique = true
			};
			CreateIndexModel<BC26DataModel> indexModel = new CreateIndexModel<BC26DataModel>(indexKeysDefinition, indexOptions);
			collection.Indexes.CreateOne(indexModel, (CreateOneIndexOptions)null, default(CancellationToken));
		}
	}

	private static List<ZData> GetZDataFromTo(long device_id, DateTime from, DateTime to, SortDefinition<ZData> sort)
	{
		if (device_id == 5209872)
		{
			DateTime thresholdDate = new DateTime(2026, 4, 20);
			if (from < thresholdDate.AddDays(1.0))
			{
				from = thresholdDate.AddDays(1.0);
			}
		}
		DateTime dateThreshold = DateTime.UtcNow.AddHours(7.0).AddMonths(-3);
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		Dictionary<DateTime, ZData> dict = new Dictionary<DateTime, ZData>();
		DateTime date = from.Date;
		while (date <= to.AddSeconds(-1.0).Date)
		{
			long updatetime_threshold_ts = new DateTimeOffset(date.AddDays(-1.0)).ToUnixTimeSeconds();
			string collectionName = "tbl_zdata_" + date.ToString("yyyyMMdd");
			if (collectionList.Contains(collectionName))
			{
				IMongoCollection<ZData> collection = Program.mongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
				if (date < dateThreshold && Program.backupMongoDb != null)
				{
					collection = Program.backupMongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
				}
				if (collection != null)
				{
					FilterDefinition<ZData> filter = Builders<ZData>.Filter.And(new FilterDefinition<ZData>[4]
					{
						Builders<ZData>.Filter.Eq<long>((Expression<Func<ZData, long>>)((ZData x) => x.device_id), device_id),
						Builders<ZData>.Filter.Gte<DateTime>((Expression<Func<ZData, DateTime>>)((ZData x) => x.timestamp), from),
						Builders<ZData>.Filter.Lt<DateTime>((Expression<Func<ZData, DateTime>>)((ZData x) => x.timestamp), to),
						Builders<ZData>.Filter.Gte<long>((Expression<Func<ZData, long>>)((ZData x) => x.updatetime_utc), updatetime_threshold_ts)
					});
					List<ZData> zdatas = IAsyncCursorSourceExtensions.ToList<ZData>((IAsyncCursorSource<ZData>)(object)IMongoCollectionExtensions.Find<ZData>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
					foreach (ZData zdata in zdatas)
					{
						dict[zdata.timestamp] = zdata;
					}
				}
			}
			date = date.AddDays(1.0);
		}
		DateTime today = DateTime.UtcNow.AddHours(7.0).Date;
		if (to.Date >= today)
		{
			DeviceLastData lastdata = DeviceLastData.GetByDeviceId(device_id);
			if (lastdata != null && lastdata.trktime >= from && lastdata.trktime < to && !dict.ContainsKey(lastdata.trktime))
			{
				dict[lastdata.trktime] = lastdata.ToZData();
			}
		}
		return DeviceDataProcess.FilterAnomalousPoints(dict.Values.ToList());
	}

	private static List<ZSpeed> GetZSpeedFromTo(long device_id, DateTime from, DateTime to, SortDefinition<ZSpeed> sort)
	{
		if (device_id == 5209872)
		{
			DateTime thresholdDate = new DateTime(2026, 4, 20);
			if (from < thresholdDate.AddDays(1.0))
			{
				from = thresholdDate.AddDays(1.0);
			}
		}
		DateTime dateThreshold = DateTime.UtcNow.AddHours(7.0).AddMonths(-3);
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		Dictionary<DateTime, ZSpeed> dict = new Dictionary<DateTime, ZSpeed>();
		DateTime date = from.Date;
		while (date <= to.AddSeconds(-1.0).Date)
		{
			long updatetime_threshold_ts = new DateTimeOffset(date.AddDays(-1.0)).ToUnixTimeSeconds();
			string collectionName = "tbl_zspeed_" + date.ToString("yyyyMMdd");
			if (collectionList.Contains(collectionName))
			{
				IMongoCollection<ZSpeed> collection = Program.mongoDb.GetCollection<ZSpeed>(collectionName, (MongoCollectionSettings)null);
				if (date < dateThreshold && Program.backupMongoDb != null)
				{
					collection = Program.backupMongoDb.GetCollection<ZSpeed>(collectionName, (MongoCollectionSettings)null);
				}
				if (collection != null)
				{
					FilterDefinition<ZSpeed> filter = Builders<ZSpeed>.Filter.And(new FilterDefinition<ZSpeed>[4]
					{
						Builders<ZSpeed>.Filter.Eq<long>((Expression<Func<ZSpeed, long>>)((ZSpeed x) => x.device_id), device_id),
						Builders<ZSpeed>.Filter.Gte<DateTime>((Expression<Func<ZSpeed, DateTime>>)((ZSpeed x) => x.timestamp), from),
						Builders<ZSpeed>.Filter.Lt<DateTime>((Expression<Func<ZSpeed, DateTime>>)((ZSpeed x) => x.timestamp), to),
						Builders<ZSpeed>.Filter.Gte<long>((Expression<Func<ZSpeed, long>>)((ZSpeed x) => x.updatetime_utc), updatetime_threshold_ts)
					});
					List<ZSpeed> points = IAsyncCursorSourceExtensions.ToList<ZSpeed>((IAsyncCursorSource<ZSpeed>)(object)IMongoCollectionExtensions.Find<ZSpeed>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
					foreach (ZSpeed p in points)
					{
						dict[p.timestamp] = p;
					}
				}
			}
			date = date.AddDays(1.0);
		}
		return dict.Values.ToList();
	}

	public static List<ZData> GetZDataByDate(long device_id, DateTime date)
	{
		if (device_id == 5209872)
		{
			DateTime thresholdDate = new DateTime(2026, 4, 20);
			if (date <= thresholdDate)
			{
				return new List<ZData>();
			}
		}
		DateTime dateThreshold = DateTime.UtcNow.AddHours(7.0).AddMonths(-3);
		long updatetime_threshold_ts = new DateTimeOffset(date.AddDays(-1.0)).ToUnixTimeSeconds();
		string collectionName = "tbl_zdata_" + date.ToString("yyyyMMdd");
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		if (!collectionList.Contains(collectionName))
		{
			return new List<ZData>();
		}
		IMongoCollection<ZData> collection = Program.mongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
		if (date < dateThreshold && Program.backupMongoDb != null)
		{
			collection = Program.backupMongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
		}
		FilterDefinition<ZData> filter = Builders<ZData>.Filter.And(new FilterDefinition<ZData>[2]
		{
			Builders<ZData>.Filter.Eq<long>((Expression<Func<ZData, long>>)((ZData x) => x.device_id), device_id),
			Builders<ZData>.Filter.Gte<long>((Expression<Func<ZData, long>>)((ZData x) => x.updatetime_utc), updatetime_threshold_ts)
		});
		SortDefinition<ZData> sort = Builders<ZData>.Sort.Ascending((Expression<Func<ZData, object>>)((ZData x) => x.timestamp));
		List<ZData> zdatas = IAsyncCursorSourceExtensions.ToList<ZData>((IAsyncCursorSource<ZData>)(object)IMongoCollectionExtensions.Find<ZData>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
		Dictionary<DateTime, ZData> dict = new Dictionary<DateTime, ZData>();
		foreach (ZData zdata in zdatas)
		{
			dict[zdata.timestamp] = zdata;
		}
		DateTime today = DateTime.UtcNow.AddHours(7.0).Date;
		if (date.Date == today)
		{
			DeviceLastData lastdata = DeviceLastData.GetByDeviceId(device_id);
			if (lastdata != null && lastdata.trktime.Date == date.Date && !dict.ContainsKey(lastdata.trktime))
			{
				dict[lastdata.trktime] = lastdata.ToZData();
			}
		}
		return DeviceDataProcess.FilterAnomalousPoints(dict.Values.ToList());
	}

	public static List<ZData> GetZDataFromToDESC(long device_id, DateTime from, DateTime to)
	{
		SortDefinition<ZData> sort = Builders<ZData>.Sort.Descending((Expression<Func<ZData, object>>)((ZData x) => x.timestamp));
		return GetZDataFromTo(device_id, from, to, sort);
	}

	public static List<ZData> GetZDataFromToASC(long device_id, DateTime from, DateTime to)
	{
		SortDefinition<ZData> sort = Builders<ZData>.Sort.Ascending((Expression<Func<ZData, object>>)((ZData x) => x.timestamp));
		return GetZDataFromTo(device_id, from, to, sort);
	}

	public static Dictionary<string, List<ZData>> GetZDataFromToASCAsDateDict(long device_id, DateTime from, DateTime to)
	{
		if (device_id == 5209872)
		{
			DateTime thresholdDate = new DateTime(2026, 4, 20);
			if (from < thresholdDate.AddDays(1.0))
			{
				from = thresholdDate.AddDays(1.0);
			}
		}
		DateTime dateThreshold = DateTime.UtcNow.AddHours(7.0).AddMonths(-3);
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		Dictionary<string, Dictionary<DateTime, ZData>> dict = new Dictionary<string, Dictionary<DateTime, ZData>>();
		DateTime date = from.Date;
		while (date <= to.AddSeconds(-1.0).Date)
		{
			long updatetime_threshold_ts = new DateTimeOffset(date.AddDays(-1.0)).ToUnixTimeSeconds();
			string dateKey = date.ToString("yyyy-MM-dd");
			if (!dict.ContainsKey(dateKey))
			{
				dict[dateKey] = new Dictionary<DateTime, ZData>();
			}
			string collectionName = "tbl_zdata_" + date.ToString("yyyyMMdd");
			if (collectionList.Contains(collectionName))
			{
				IMongoCollection<ZData> collection = Program.mongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
				if (date < dateThreshold && Program.backupMongoDb != null)
				{
					collection = Program.backupMongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
				}
				FilterDefinition<ZData> filter = Builders<ZData>.Filter.And(new FilterDefinition<ZData>[4]
				{
					Builders<ZData>.Filter.Eq<long>((Expression<Func<ZData, long>>)((ZData x) => x.device_id), device_id),
					Builders<ZData>.Filter.Gte<DateTime>((Expression<Func<ZData, DateTime>>)((ZData x) => x.timestamp), from),
					Builders<ZData>.Filter.Lt<DateTime>((Expression<Func<ZData, DateTime>>)((ZData x) => x.timestamp), to),
					Builders<ZData>.Filter.Gte<long>((Expression<Func<ZData, long>>)((ZData x) => x.updatetime_utc), updatetime_threshold_ts)
				});
				SortDefinition<ZData> sort = Builders<ZData>.Sort.Ascending((Expression<Func<ZData, object>>)((ZData x) => x.timestamp));
				List<ZData> zdatas = IAsyncCursorSourceExtensions.ToList<ZData>((IAsyncCursorSource<ZData>)(object)IMongoCollectionExtensions.Find<ZData>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
				foreach (ZData zdata in zdatas)
				{
					dict[dateKey][zdata.timestamp] = zdata;
				}
			}
			date = date.AddDays(1.0);
		}
		DateTime today = DateTime.UtcNow.AddHours(7.0).Date;
		if (to.Date >= today)
		{
			DeviceLastData lastdata = DeviceLastData.GetByDeviceId(device_id);
			if (lastdata != null && lastdata.trktime >= from && lastdata.trktime < to)
			{
				string lastdateDateKey = lastdata.trktime.Date.ToString("yyyy-MM-dd");
				if (!dict.ContainsKey(lastdateDateKey))
				{
					dict[lastdateDateKey] = new Dictionary<DateTime, ZData>();
				}
				if (!dict[lastdateDateKey].ContainsKey(lastdata.trktime))
				{
					dict[lastdateDateKey][lastdata.trktime] = lastdata.ToZData();
				}
			}
		}
		return dict.ToDictionary((KeyValuePair<string, Dictionary<DateTime, ZData>> a) => a.Key, (KeyValuePair<string, Dictionary<DateTime, ZData>> a) => DeviceDataProcess.FilterAnomalousPoints(a.Value.Values.ToList()));
	}

	public static List<ZData> GetZDataFromToAndDrivers(long device_id, DateTime from, DateTime to, List<string> drivers)
	{
		if (device_id == 5209872)
		{
			DateTime thresholdDate = new DateTime(2026, 4, 20);
			if (from < thresholdDate.AddDays(1.0))
			{
				from = thresholdDate.AddDays(1.0);
			}
		}
		DateTime dateThreshold = DateTime.UtcNow.AddHours(7.0).AddMonths(-3);
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		Dictionary<DateTime, ZData> dict = new Dictionary<DateTime, ZData>();
		DateTime date = from.Date;
		while (date <= to.AddSeconds(-1.0).Date)
		{
			long updatetime_threshold_ts = new DateTimeOffset(date.AddDays(-1.0)).ToUnixTimeSeconds();
			string collectionName = "tbl_zdata_" + date.ToString("yyyyMMdd");
			if (collectionList.Contains(collectionName))
			{
				IMongoCollection<ZData> collection = Program.mongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
				if (date < dateThreshold && Program.backupMongoDb != null)
				{
					collection = Program.backupMongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
				}
				FilterDefinition<ZData> filter = Builders<ZData>.Filter.And(new FilterDefinition<ZData>[5]
				{
					Builders<ZData>.Filter.Eq<long>((Expression<Func<ZData, long>>)((ZData x) => x.device_id), device_id),
					Builders<ZData>.Filter.Gte<DateTime>((Expression<Func<ZData, DateTime>>)((ZData x) => x.timestamp), from),
					Builders<ZData>.Filter.Lt<DateTime>((Expression<Func<ZData, DateTime>>)((ZData x) => x.timestamp), to),
					Builders<ZData>.Filter.In<string>((Expression<Func<ZData, string>>)((ZData x) => x.driver_code), (IEnumerable<string>)drivers),
					Builders<ZData>.Filter.Gte<long>((Expression<Func<ZData, long>>)((ZData x) => x.updatetime_utc), updatetime_threshold_ts)
				});
				SortDefinition<ZData> sort = Builders<ZData>.Sort.Ascending((Expression<Func<ZData, object>>)((ZData x) => x.timestamp));
				List<ZData> zdatas = IAsyncCursorSourceExtensions.ToList<ZData>((IAsyncCursorSource<ZData>)(object)IMongoCollectionExtensions.Find<ZData>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
				foreach (ZData zdata in zdatas)
				{
					dict[zdata.timestamp] = zdata;
				}
			}
			date = date.AddDays(1.0);
		}
		DateTime today = DateTime.UtcNow.AddHours(7.0).Date;
		if (to.Date >= today)
		{
			DeviceLastData lastdata = DeviceLastData.GetByDeviceId(device_id);
			if (lastdata != null && lastdata.trktime >= from && lastdata.trktime < to && drivers.Contains(lastdata.drivercode) && !dict.ContainsKey(lastdata.trktime))
			{
				dict[lastdata.trktime] = lastdata.ToZData();
			}
		}
		return DeviceDataProcess.FilterAnomalousPoints(dict.Values.ToList());
	}

	public static Dictionary<string, List<ZData>> GetZDataFromToASCAdDriversAsDateDict(long device_id, DateTime from, DateTime to, List<string> drivers)
	{
		if (device_id == 5209872)
		{
			DateTime thresholdDate = new DateTime(2026, 4, 20);
			if (from < thresholdDate.AddDays(1.0))
			{
				from = thresholdDate.AddDays(1.0);
			}
		}
		DateTime dateThreshold = DateTime.UtcNow.AddHours(7.0).AddMonths(-3);
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		Dictionary<string, Dictionary<DateTime, ZData>> dict = new Dictionary<string, Dictionary<DateTime, ZData>>();
		DateTime date = from.Date;
		while (date <= to.AddSeconds(-1.0).Date)
		{
			long updatetime_threshold_ts = new DateTimeOffset(date.AddDays(-1.0)).ToUnixTimeSeconds();
			string dateKey = date.ToString("yyyy-MM-dd");
			if (!dict.ContainsKey(dateKey))
			{
				dict[dateKey] = new Dictionary<DateTime, ZData>();
			}
			string collectionName = "tbl_zdata_" + date.ToString("yyyyMMdd");
			if (collectionList.Contains(collectionName))
			{
				IMongoCollection<ZData> collection = Program.mongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
				if (date < dateThreshold && Program.backupMongoDb != null)
				{
					collection = Program.backupMongoDb.GetCollection<ZData>(collectionName, (MongoCollectionSettings)null);
				}
				FilterDefinition<ZData> filter = Builders<ZData>.Filter.And(new FilterDefinition<ZData>[5]
				{
					Builders<ZData>.Filter.Eq<long>((Expression<Func<ZData, long>>)((ZData x) => x.device_id), device_id),
					Builders<ZData>.Filter.Gte<DateTime>((Expression<Func<ZData, DateTime>>)((ZData x) => x.timestamp), from),
					Builders<ZData>.Filter.Lt<DateTime>((Expression<Func<ZData, DateTime>>)((ZData x) => x.timestamp), to),
					Builders<ZData>.Filter.In<string>((Expression<Func<ZData, string>>)((ZData x) => x.driver_code), (IEnumerable<string>)drivers),
					Builders<ZData>.Filter.Gte<long>((Expression<Func<ZData, long>>)((ZData x) => x.updatetime_utc), updatetime_threshold_ts)
				});
				SortDefinition<ZData> sort = Builders<ZData>.Sort.Ascending((Expression<Func<ZData, object>>)((ZData x) => x.timestamp));
				List<ZData> zdatas = IAsyncCursorSourceExtensions.ToList<ZData>((IAsyncCursorSource<ZData>)(object)IMongoCollectionExtensions.Find<ZData>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
				foreach (ZData zdata in zdatas)
				{
					dict[dateKey][zdata.timestamp] = zdata;
				}
			}
			date = date.AddDays(1.0);
		}
		DateTime today = DateTime.UtcNow.AddHours(7.0).Date;
		if (to.Date >= today)
		{
			DeviceLastData lastdata = DeviceLastData.GetByDeviceId(device_id);
			if (lastdata != null && lastdata.trktime >= from && lastdata.trktime < to && drivers.Contains(lastdata.drivercode))
			{
				string lastdateDateKey = lastdata.trktime.Date.ToString("yyyy-MM-dd");
				if (!dict.ContainsKey(lastdateDateKey))
				{
					dict[lastdateDateKey] = new Dictionary<DateTime, ZData>();
				}
				if (!dict[lastdateDateKey].ContainsKey(lastdata.trktime))
				{
					dict[lastdateDateKey][lastdata.trktime] = lastdata.ToZData();
				}
			}
		}
		return dict.ToDictionary((KeyValuePair<string, Dictionary<DateTime, ZData>> a) => a.Key, (KeyValuePair<string, Dictionary<DateTime, ZData>> a) => DeviceDataProcess.FilterAnomalousPoints(a.Value.Values.ToList()));
	}

	public static List<ZSpeed> GetZSpeedByDate(long device_id, DateTime date)
	{
		DateTime dateThreshold = DateTime.UtcNow.AddHours(7.0).AddMonths(-3);
		long updatetime_threshold_ts = new DateTimeOffset(date.AddDays(-1.0)).ToUnixTimeSeconds();
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		string collectionName = "tbl_zspeed_" + date.ToString("yyyyMMdd");
		if (!collectionList.Contains(collectionName))
		{
			return new List<ZSpeed>();
		}
		IMongoCollection<ZSpeed> collection = Program.mongoDb.GetCollection<ZSpeed>(collectionName, (MongoCollectionSettings)null);
		if (date < dateThreshold && Program.backupMongoDb != null)
		{
			collection = Program.backupMongoDb.GetCollection<ZSpeed>(collectionName, (MongoCollectionSettings)null);
		}
		FilterDefinition<ZSpeed> filter = Builders<ZSpeed>.Filter.And(new FilterDefinition<ZSpeed>[2]
		{
			Builders<ZSpeed>.Filter.Eq<long>((Expression<Func<ZSpeed, long>>)((ZSpeed x) => x.device_id), device_id),
			Builders<ZSpeed>.Filter.Gte<long>((Expression<Func<ZSpeed, long>>)((ZSpeed x) => x.updatetime_utc), updatetime_threshold_ts)
		});
		SortDefinition<ZSpeed> sort = Builders<ZSpeed>.Sort.Ascending((Expression<Func<ZSpeed, object>>)((ZSpeed x) => x.timestamp));
		List<ZSpeed> points = IAsyncCursorSourceExtensions.ToList<ZSpeed>((IAsyncCursorSource<ZSpeed>)(object)IMongoCollectionExtensions.Find<ZSpeed>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
		Dictionary<DateTime, ZSpeed> dict = new Dictionary<DateTime, ZSpeed>();
		foreach (ZSpeed p in points)
		{
			dict[p.timestamp] = p;
		}
		return dict.Values.ToList();
	}

	public static List<ZSpeed> GetZSpeedFromToDESC(long device_id, DateTime from, DateTime to)
	{
		SortDefinition<ZSpeed> sort = Builders<ZSpeed>.Sort.Descending((Expression<Func<ZSpeed, object>>)((ZSpeed x) => x.timestamp));
		return GetZSpeedFromTo(device_id, from, to, sort);
	}

	public static List<ZSpeed> GetZSpeedFromToASC(long device_id, DateTime from, DateTime to)
	{
		SortDefinition<ZSpeed> sort = Builders<ZSpeed>.Sort.Ascending((Expression<Func<ZSpeed, object>>)((ZSpeed x) => x.timestamp));
		return GetZSpeedFromTo(device_id, from, to, sort);
	}

	public static Dictionary<string, List<ZSpeed>> GetZSpeedFromToASCAsDateDict(long device_id, DateTime from, DateTime to)
	{
		DateTime dateThreshold = DateTime.UtcNow.AddHours(7.0).AddMonths(-3);
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		Dictionary<string, Dictionary<DateTime, ZSpeed>> dict = new Dictionary<string, Dictionary<DateTime, ZSpeed>>();
		DateTime date = from.Date;
		while (date <= to.AddSeconds(-1.0).Date)
		{
			long updatetime_threshold_ts = new DateTimeOffset(date.AddDays(-1.0)).ToUnixTimeSeconds();
			string dateKey = date.ToString("yyyy-MM-dd");
			if (!dict.ContainsKey(dateKey))
			{
				dict[dateKey] = new Dictionary<DateTime, ZSpeed>();
			}
			string collectionName = "tbl_zspeed_" + date.ToString("yyyyMMdd");
			if (collectionList.Contains(collectionName))
			{
				IMongoCollection<ZSpeed> collection = Program.mongoDb.GetCollection<ZSpeed>(collectionName, (MongoCollectionSettings)null);
				if (date < dateThreshold && Program.backupMongoDb != null)
				{
					collection = Program.backupMongoDb.GetCollection<ZSpeed>(collectionName, (MongoCollectionSettings)null);
				}
				FilterDefinition<ZSpeed> filter = Builders<ZSpeed>.Filter.And(new FilterDefinition<ZSpeed>[4]
				{
					Builders<ZSpeed>.Filter.Eq<long>((Expression<Func<ZSpeed, long>>)((ZSpeed x) => x.device_id), device_id),
					Builders<ZSpeed>.Filter.Gte<DateTime>((Expression<Func<ZSpeed, DateTime>>)((ZSpeed x) => x.timestamp), from),
					Builders<ZSpeed>.Filter.Lt<DateTime>((Expression<Func<ZSpeed, DateTime>>)((ZSpeed x) => x.timestamp), to),
					Builders<ZSpeed>.Filter.Gte<long>((Expression<Func<ZSpeed, long>>)((ZSpeed x) => x.updatetime_utc), updatetime_threshold_ts)
				});
				SortDefinition<ZSpeed> sort = Builders<ZSpeed>.Sort.Ascending((Expression<Func<ZSpeed, object>>)((ZSpeed x) => x.timestamp));
				List<ZSpeed> points = IAsyncCursorSourceExtensions.ToList<ZSpeed>((IAsyncCursorSource<ZSpeed>)(object)IMongoCollectionExtensions.Find<ZSpeed>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
				foreach (ZSpeed p in points)
				{
					dict[dateKey][p.timestamp] = p;
				}
			}
			date = date.AddDays(1.0);
		}
		return dict.ToDictionary((KeyValuePair<string, Dictionary<DateTime, ZSpeed>> a) => a.Key, (KeyValuePair<string, Dictionary<DateTime, ZSpeed>> a) => a.Value.Values.ToList());
	}

	public static List<ZDriver> GetZDriverFromTo(string driver_license, DateTime from, DateTime to)
	{
		string collectionName = "tbl_zdrivers";
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		Dictionary<DateTime, ZDriver> dict = new Dictionary<DateTime, ZDriver>();
		if (!collectionList.Contains(collectionName))
		{
			return new List<ZDriver>();
		}
		IMongoCollection<ZDriver> collection = Program.mongoDb.GetCollection<ZDriver>(collectionName, (MongoCollectionSettings)null);
		if (collection == null)
		{
			return new List<ZDriver>();
		}
		FilterDefinition<ZDriver> filter = Builders<ZDriver>.Filter.And(new FilterDefinition<ZDriver>[3]
		{
			Builders<ZDriver>.Filter.Eq<string>((Expression<Func<ZDriver, string>>)((ZDriver x) => x.driver_license), driver_license),
			Builders<ZDriver>.Filter.Gte<DateTime>((Expression<Func<ZDriver, DateTime>>)((ZDriver x) => x.timestamp), from),
			Builders<ZDriver>.Filter.Lt<DateTime>((Expression<Func<ZDriver, DateTime>>)((ZDriver x) => x.timestamp), to)
		});
		SortDefinition<ZDriver> sort = Builders<ZDriver>.Sort.Ascending((Expression<Func<ZDriver, object>>)((ZDriver x) => x.timestamp));
		List<ZDriver> drivers = IAsyncCursorSourceExtensions.ToList<ZDriver>((IAsyncCursorSource<ZDriver>)(object)IMongoCollectionExtensions.Find<ZDriver>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
		foreach (ZDriver d in drivers)
		{
			dict[d.timestamp] = d;
		}
		return dict.Values.ToList();
	}

	public static List<ZDriver> GetZDriverFromToByDeviceId(long device_id, DateTime from, DateTime to)
	{
		string collectionName = "tbl_zdrivers";
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		if (!collectionList.Contains(collectionName))
		{
			return new List<ZDriver>();
		}
		IMongoCollection<ZDriver> collection = Program.mongoDb.GetCollection<ZDriver>(collectionName, (MongoCollectionSettings)null);
		if (collection == null)
		{
			return new List<ZDriver>();
		}
		FilterDefinition<ZDriver> filter = Builders<ZDriver>.Filter.And(new FilterDefinition<ZDriver>[3]
		{
			Builders<ZDriver>.Filter.Eq<long>((Expression<Func<ZDriver, long>>)((ZDriver x) => x.device_id), device_id),
			Builders<ZDriver>.Filter.Gte<DateTime>((Expression<Func<ZDriver, DateTime>>)((ZDriver x) => x.timestamp), from),
			Builders<ZDriver>.Filter.Lt<DateTime>((Expression<Func<ZDriver, DateTime>>)((ZDriver x) => x.timestamp), to)
		});
		SortDefinition<ZDriver> sort = Builders<ZDriver>.Sort.Ascending((Expression<Func<ZDriver, object>>)((ZDriver x) => x.timestamp));
		return IAsyncCursorSourceExtensions.ToList<ZDriver>((IAsyncCursorSource<ZDriver>)(object)IMongoCollectionExtensions.Find<ZDriver>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
	}

	public static List<ZDriver> GetZDriverFromToByDeviceIdAndDriver(string driver_license, long device_id, DateTime from, DateTime to)
	{
		string collectionName = "tbl_zdrivers";
		List<string> collectionList = IAsyncCursorExtensions.ToList<string>(Program.mongoDb.ListCollectionNames((ListCollectionNamesOptions)null, default(CancellationToken)), default(CancellationToken));
		Dictionary<DateTime, ZDriver> dict = new Dictionary<DateTime, ZDriver>();
		if (!collectionList.Contains(collectionName))
		{
			return new List<ZDriver>();
		}
		IMongoCollection<ZDriver> collection = Program.mongoDb.GetCollection<ZDriver>(collectionName, (MongoCollectionSettings)null);
		if (collection == null)
		{
			return new List<ZDriver>();
		}
		FilterDefinition<ZDriver> filter = Builders<ZDriver>.Filter.And(new FilterDefinition<ZDriver>[4]
		{
			Builders<ZDriver>.Filter.Eq<string>((Expression<Func<ZDriver, string>>)((ZDriver x) => x.driver_license), driver_license),
			Builders<ZDriver>.Filter.Eq<long>((Expression<Func<ZDriver, long>>)((ZDriver x) => x.device_id), device_id),
			Builders<ZDriver>.Filter.Gte<DateTime>((Expression<Func<ZDriver, DateTime>>)((ZDriver x) => x.timestamp), from),
			Builders<ZDriver>.Filter.Lt<DateTime>((Expression<Func<ZDriver, DateTime>>)((ZDriver x) => x.timestamp), to)
		});
		SortDefinition<ZDriver> sort = Builders<ZDriver>.Sort.Ascending((Expression<Func<ZDriver, object>>)((ZDriver x) => x.timestamp));
		List<ZDriver> drivers = IAsyncCursorSourceExtensions.ToList<ZDriver>((IAsyncCursorSource<ZDriver>)(object)IMongoCollectionExtensions.Find<ZDriver>(collection, filter, (FindOptions)null).Sort(sort), default(CancellationToken));
		foreach (ZDriver d in drivers)
		{
			dict[d.timestamp] = d;
		}
		return dict.Values.ToList();
	}
}
