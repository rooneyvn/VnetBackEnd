using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using MongoDB.Bson;
using MongoDB.Driver;
using MySqlConnector;
using VNET_AT_Backend.Models.Common;
using VNET_AT_Backend.Models.DeviceData;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.DAO;

public class MongoDbCommon
{
	public static IMongoDatabase GetMongoDBConnection(string username)
	{
		string password = MF.Base64Encode(username + "@2025").Replace("=", "");
		string connectionString = $"mongodb://{username}:{password}@localhost:20007/vnet_data";
		MongoClient dbClient = new MongoClient(connectionString);
		string dbName = connectionString.Split('/').Last();
		return dbClient.GetDatabase(dbName);
	}

	public static void MigrateDatabase01()
	{
		List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
		for (int i = 0; i < collectionList.Count; i++)
		{
			string collectionName = collectionList[i];
			if (collectionName.StartsWith("zdata_"))
			{
				string newCollectionName = "tbl_" + collectionName;
				if (collectionList.Contains(newCollectionName))
				{
					Program.WriteLine(i + ". Time series collection `" + collectionName + " already exists!");
					continue;
				}
				CreateCollectionOptions options = new CreateCollectionOptions
				{
					TimeSeriesOptions = new TimeSeriesOptions("timestamp")
				};
				Program.mongoDb.CreateCollection(newCollectionName, options);
				Program.WriteLine(i + ". Time series collection `" + newCollectionName + "` created");
				IMongoCollection<ZData> newCollection = Program.mongoDb.GetCollection<ZData>(newCollectionName);
				IMongoCollection<ZData> sourceCollection = Program.mongoDb.GetCollection<ZData>(collectionName);
				List<ZData> documents = sourceCollection.Find(new BsonDocument()).ToList();
				if (documents.Count > 0)
				{
					newCollection.InsertMany(documents);
				}
				Program.WriteLine($"{i}. Copied {documents.Count} documents from `{collectionName}` to `{newCollectionName}`");
				Program.mongoDb.DropCollection(collectionName);
			}
			else if (collectionName.StartsWith("zspeed_"))
			{
				Program.mongoDb.DropCollection(collectionName);
				Program.WriteLine(i + ". Collection `" + collectionName + "` deleted");
			}
		}
	}

	public static void MoveDataToDateCollectionThenDeleteByDeviceId()
	{
		List<long> deviceIds = new List<long>();
		using (MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
		{
			connection.Open();
			MySqlCommand command = new MySqlCommand("SELECT device_id, updatetime_utc FROM tbl_lastdata_topgps", connection);
			using MySqlDataReader reader = command.ExecuteReader();
			while (reader.Read())
			{
				long device_id = reader.GetInt64(0);
				long updatetime_utc = reader.GetInt64(1);
				if (updatetime_utc > 0)
				{
					deviceIds.Add(device_id);
				}
			}
		}
		deviceIds.Reverse();
		List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
		DateTime dateFrom = DateTime.ParseExact("20250510", "yyyyMMdd", CultureInfo.InvariantCulture);
		DateTime dateTo = DateTime.ParseExact("20250613", "yyyyMMdd", CultureInfo.InvariantCulture);
		IMongoCollection<ZData> sourceZdataCollection = Program.mongoDb.GetCollection<ZData>("tbl_zdatas");
		IMongoCollection<ZSpeed> sourceZspeedCollection = Program.mongoDb.GetCollection<ZSpeed>("tbl_zspeeds");
		for (int i = 0; i < deviceIds.Count; i++)
		{
			long deviceId = deviceIds[i];
			int zdataDeletedCount = 0;
			DateTime date2 = dateFrom;
			while (date2 <= dateTo)
			{
				FilterDefinition<ZData> filter = Builders<ZData>.Filter.And(Builders<ZData>.Filter.Eq((ZData z) => z.device_id, deviceId), Builders<ZData>.Filter.Gte((ZData z) => z.timestamp, date2), Builders<ZData>.Filter.Lt((ZData z) => z.timestamp, date2.AddDays(1.0)));
				List<ZData> documents = sourceZdataCollection.Find(filter).ToList();
				if (documents.Count > 0)
				{
					string yyyyMMdd = date2.ToString("yyyyMMdd");
					string collectionName = "tbl_zdata_" + yyyyMMdd;
					if (!collectionList.Contains(collectionName))
					{
						CreateTimeSeriesZdataCollectionByDate(date2);
					}
					IMongoCollection<ZData> targetCollection = Program.mongoDb.GetCollection<ZData>(collectionName);
					targetCollection.InsertMany(documents);
					Logger.PrintLog($"[At {yyyyMMdd}] Copied {documents.Count} documents from `tbl_zdatas` to `{collectionName}` for device_id {deviceId}");
					Thread.Sleep(100);
					zdataDeletedCount += documents.Count;
				}
				date2 = date2.AddDays(1.0);
			}
			if (zdataDeletedCount > 0)
			{
				FilterDefinition<ZData> deleteFilter2 = Builders<ZData>.Filter.And(Builders<ZData>.Filter.Eq((ZData z) => z.device_id, deviceId));
				DeleteResult delateResult = sourceZdataCollection.DeleteMany(deleteFilter2);
				Thread.Sleep(1000);
			}
			Logger.PrintLog($"[{i + 1}/{deviceIds.Count}] Deleted {zdataDeletedCount} documents from `tbl_zdatas` for device_id {deviceId}", ConsoleColor.Red);
			int zspeedDeletedCount = 0;
			DateTime date = dateFrom;
			while (date <= dateTo)
			{
				FilterDefinition<ZSpeed> filter2 = Builders<ZSpeed>.Filter.And(Builders<ZSpeed>.Filter.Eq((ZSpeed z) => z.device_id, deviceId), Builders<ZSpeed>.Filter.Gte((ZSpeed z) => z.timestamp, date), Builders<ZSpeed>.Filter.Lt((ZSpeed z) => z.timestamp, date.AddDays(1.0)));
				List<ZSpeed> documents2 = sourceZspeedCollection.Find(filter2).ToList();
				if (documents2.Count > 0)
				{
					string yyyyMMdd2 = date.ToString("yyyyMMdd");
					string collectionName2 = "tbl_zspeed_" + yyyyMMdd2;
					if (!collectionList.Contains(collectionName2))
					{
						CreateTimeSeriesZspeedCollectionByDate(date);
					}
					IMongoCollection<ZSpeed> targetCollection2 = Program.mongoDb.GetCollection<ZSpeed>(collectionName2);
					targetCollection2.InsertMany(documents2);
					Logger.PrintLog($"[At {yyyyMMdd2}] Copied {documents2.Count} documents from `tbl_zspeeds` to `{collectionName2}` for device_id {deviceId}");
					Thread.Sleep(100);
					zspeedDeletedCount += documents2.Count;
				}
				date = date.AddDays(1.0);
			}
			if (zspeedDeletedCount > 0)
			{
				FilterDefinition<ZSpeed> deleteFilter = Builders<ZSpeed>.Filter.And(Builders<ZSpeed>.Filter.Eq((ZSpeed z) => z.device_id, deviceId));
				DeleteResult deleteResult = sourceZspeedCollection.DeleteMany(deleteFilter);
				Thread.Sleep(1000);
			}
			Logger.PrintLog($"[{i + 1}/{deviceIds.Count}] Deleted {zdataDeletedCount} documents from `tbl_zspeeds` for device_id {deviceId}", ConsoleColor.Red);
		}
	}

	public static void MoveDataToNewCollection(List<string> collectionList, string collectionName, string newCollectionName)
	{
		if (!collectionList.Contains(collectionName))
		{
			Program.WriteLine("Time series collection `" + collectionName + " not found!");
			return;
		}
		if (collectionList.Contains(newCollectionName))
		{
			Program.WriteLine("Time series collection `" + collectionName + " already exists!");
			return;
		}
		CreateCollectionOptions options = new CreateCollectionOptions
		{
			TimeSeriesOptions = new TimeSeriesOptions("timestamp")
		};
		Program.mongoDb.CreateCollection(newCollectionName, options);
		Program.WriteLine("Time series collection `" + newCollectionName + "` created");
		IMongoCollection<ZData> newCollection = Program.mongoDb.GetCollection<ZData>(newCollectionName);
		IMongoCollection<ZData> sourceCollection = Program.mongoDb.GetCollection<ZData>(collectionName);
		List<ZData> documents = sourceCollection.Find(new BsonDocument()).ToList();
		if (documents.Count > 0)
		{
			newCollection.InsertMany(documents);
		}
		Program.WriteLine($"Copied {documents.Count} documents from `{collectionName}` to `{newCollectionName}`");
	}

	public static void CreateDateCollectionFromTo()
	{
		DateTime from = DateTime.ParseExact("20250401", "yyyyMMdd", CultureInfo.InvariantCulture);
		DateTime to = DateTime.ParseExact("20250501", "yyyyMMdd", CultureInfo.InvariantCulture);
		List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
		DateTime date = from;
		while (date <= to)
		{
			string yyyyMMdd = date.ToString("yyyyMMdd");
			if (!collectionList.Contains("tbl_zdata_" + yyyyMMdd))
			{
				CreateTimeSeriesZdataCollectionByDate(date);
			}
			if (!collectionList.Contains("tbl_zspeed_" + yyyyMMdd))
			{
				CreateTimeSeriesZspeedCollectionByDate(date);
			}
			date = date.AddDays(1.0);
		}
	}

	public static void MoveDataToDateCollectionThenDrop()
	{
		InsertManyOptions options = new InsertManyOptions
		{
			IsOrdered = false
		};
		List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
		for (int i = 0; i < collectionList.Count; i++)
		{
			string collectionName = collectionList[i];
			string dateStr = collectionName.Split('_').Last();
			try
			{
				DateTime dt = DateTime.ParseExact(dateStr, "yyyyMMdd", CultureInfo.InvariantCulture);
			}
			catch (Exception)
			{
				if (!collectionName.StartsWith("tbl_zdata_") && !collectionName.StartsWith("tbl_zspeed_"))
				{
					continue;
				}
				Logger.PrintLog("Collection `" + collectionName + "` does not have date in name, processing... (" + i + "/" + collectionList.Count + ")", ConsoleColor.Yellow);
				goto IL_00e0;
			}
			continue;
			IL_00e0:
			string key;
			if (collectionName.StartsWith("tbl_zdata_"))
			{
				IMongoCollection<ZData> sourceCollection2 = Program.mongoDb.GetCollection<ZData>(collectionName);
				List<ZData> documents2 = sourceCollection2.Find(new BsonDocument()).ToList();
				Dictionary<string, List<ZData>> documentByDate2 = (from d in documents2
					group d by d.timestamp.Date.ToString("yyyyMMdd")).ToDictionary((IGrouping<string, ZData> g) => g.Key, (IGrouping<string, ZData> g) => g.ToList());
				foreach (KeyValuePair<string, List<ZData>> item in documentByDate2)
				{
					item.Deconstruct(out key, out var value);
					string yyyyMMdd2 = key;
					List<ZData> zdatas = value;
					if (zdatas.Count != 0)
					{
						string newCollectionName2 = "tbl_zdata_" + yyyyMMdd2;
						if (collectionList.Contains(newCollectionName2))
						{
							IMongoCollection<ZData> newCollection2 = Program.mongoDb.GetCollection<ZData>(newCollectionName2);
							Program.WriteLine($"Copied {zdatas.Count} documents from `{collectionName}` to `{newCollectionName2}`");
							Thread.Sleep(100);
						}
						else
						{
							Logger.PrintError("Time series collection `" + newCollectionName2 + "` not found, skipping...");
						}
					}
				}
				Program.mongoDb.DropCollection(collectionName);
				Program.WriteLine("Dropped collection `" + collectionName + "` after moving all data.");
			}
			else if (collectionName.StartsWith("tbl_zspeed_"))
			{
				IMongoCollection<ZSpeed> sourceCollection = Program.mongoDb.GetCollection<ZSpeed>(collectionName);
				List<ZSpeed> documents = sourceCollection.Find(new BsonDocument()).ToList();
				Dictionary<string, List<ZSpeed>> documentByDate = (from d in documents
					group d by d.timestamp.Date.ToString("yyyyMMdd")).ToDictionary((IGrouping<string, ZSpeed> g) => g.Key, (IGrouping<string, ZSpeed> g) => g.ToList());
				foreach (KeyValuePair<string, List<ZSpeed>> item2 in documentByDate)
				{
					item2.Deconstruct(out key, out var value2);
					string yyyyMMdd = key;
					List<ZSpeed> zspeeds = value2;
					if (zspeeds.Count != 0)
					{
						string newCollectionName = "tbl_zspeed_" + yyyyMMdd;
						if (collectionList.Contains(newCollectionName))
						{
							IMongoCollection<ZSpeed> newCollection = Program.mongoDb.GetCollection<ZSpeed>(newCollectionName);
							Program.WriteLine($"Copied {zspeeds.Count} documents from `{collectionName}` to `{newCollectionName}`");
							Thread.Sleep(100);
						}
						else
						{
							Logger.PrintError("Time series collection `" + newCollectionName + "` not found, skipping...");
						}
					}
				}
				Program.mongoDb.DropCollection(collectionName);
				Program.WriteLine("Dropped collection `" + collectionName + "` after moving all data.");
			}
			else
			{
				Logger.PrintError("Collection `" + collectionName + "` does not start with `tbl_zdata_` or `tbl_zspeed_`, skipping...");
			}
		}
	}

	public static void DeleteCollectionsWithNoDocuments()
	{
		List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
		List<string> collectionHaveData = new List<string>();
		List<string> collectionHaveNoData = new List<string>();
		foreach (string collectionName2 in collectionList.Where((string a) => !a.Contains(".")).ToList())
		{
			IMongoCollection<BsonDocument> collection = Program.mongoDb.GetCollection<BsonDocument>(collectionName2);
			long documentCount = collection.CountDocuments(new BsonDocument());
			if (documentCount == 0L)
			{
				collectionHaveNoData.Add(collectionName2);
			}
			else
			{
				collectionHaveData.Add(collectionName2);
			}
		}
		foreach (string collectionName in collectionHaveNoData)
		{
			Program.mongoDb.DropCollection(collectionName);
			Program.WriteLine("Collection `" + collectionName + "` deleted because it has no documents");
		}
	}

	public static void DeleteDataCollectionLessThanDate(DateTime date)
	{
		List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
		List<string> collectionsToDelete = new List<string>();
		foreach (string collectionName2 in collectionList.Where((string a) => !a.Contains(".")).ToList())
		{
			if (!collectionName2.StartsWith("tbl_zdata_") && !collectionName2.StartsWith("tbl_zspeed_"))
			{
				continue;
			}
			string dateStr = collectionName2.Split('_').Last();
			try
			{
				DateTime dt = DateTime.ParseExact(dateStr, "yyyyMMdd", CultureInfo.InvariantCulture);
				if (dt < date)
				{
					collectionsToDelete.Add(collectionName2);
				}
			}
			catch (Exception)
			{
				Logger.PrintError("Collection `" + collectionName2 + "` does not have date in name, skipping...");
			}
		}
		for (int i = 0; i < collectionsToDelete.Count; i++)
		{
			string collectionName = collectionsToDelete[i];
			Program.mongoDb.DropCollection(collectionName);
			Logger.PrintLog($"[{i + 1}/{collectionsToDelete.Count}] Collection `{collectionName}` deleted because it is older than {date.ToString("yyyy-MM-dd")}", ConsoleColor.Cyan);
		}
	}

	public static void UpdateZdataByTimeStamp(ZData zdata)
	{
		string yyyyMMdd = zdata.timestamp.ToString("yyyyMMdd");
		string collectionName = "tbl_zdata_" + yyyyMMdd;
		IMongoCollection<ZData> collection = Program.mongoDb.GetCollection<ZData>(collectionName);
		FilterDefinition<ZData> filter = Builders<ZData>.Filter.Eq((ZData x) => x.timestamp, zdata.timestamp);
		collection.DeleteOneAsync(filter);
		collection.InsertOne(zdata);
	}

	public static IMongoCollection<ZData> CreateTimeSeriesZdataCollectionByDate(DateTime date)
	{
		string collectionName = "tbl_zdata_" + date.ToString("yyyyMMdd");
		CreateCollectionOptions options = new CreateCollectionOptions
		{
			TimeSeriesOptions = new TimeSeriesOptions("timestamp", "device_id"),
			ExpireAfter = TimeSpan.FromDays(400.0)
		};
		Program.mongoDb.CreateCollection(collectionName, options);
		Program.WriteLine("Time series collection `" + collectionName + "` created");
		IMongoCollection<ZData> collection = Program.mongoDb.GetCollection<ZData>(collectionName);
		IndexKeysDefinition<ZData> indexKeys = Builders<ZData>.IndexKeys.Ascending((ZData z) => z.device_id).Ascending((ZData z) => z.timestamp);
		CreateIndexModel<ZData> indexModel = new CreateIndexModel<ZData>(indexKeys);
		collection.Indexes.CreateOne(indexModel);
		Program.WriteLine("Index on device_id and timestamp created for `" + collectionName + "`");
		return collection;
	}

	public static IMongoCollection<ZSpeed> CreateTimeSeriesZspeedCollectionByDate(DateTime date)
	{
		string collectionName = "tbl_zspeed_" + date.ToString("yyyyMMdd");
		CreateCollectionOptions options = new CreateCollectionOptions
		{
			TimeSeriesOptions = new TimeSeriesOptions("timestamp", "device_id"),
			ExpireAfter = TimeSpan.FromDays(400.0)
		};
		Program.mongoDb.CreateCollection(collectionName, options);
		Program.WriteLine("Time series collection `" + collectionName + "` created");
		IMongoCollection<ZSpeed> collection = Program.mongoDb.GetCollection<ZSpeed>(collectionName);
		IndexKeysDefinition<ZSpeed> indexKeys = Builders<ZSpeed>.IndexKeys.Ascending((ZSpeed z) => z.device_id).Ascending((ZSpeed z) => z.timestamp);
		CreateIndexModel<ZSpeed> indexModel = new CreateIndexModel<ZSpeed>(indexKeys);
		collection.Indexes.CreateOne(indexModel);
		Program.WriteLine("Index on device_id and timestamp created for `" + collectionName + "`");
		return collection;
	}

	public static IMongoCollection<ZDriver> CreateTimeSeriesZdriverCollectionIfNotExists()
	{
		string collectionName = "tbl_zdrivers";
		List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
		if (collectionList.Contains(collectionName))
		{
			Program.WriteLine("Time series collection `tbl_zdrivers` already exists!");
			return Program.mongoDb.GetCollection<ZDriver>(collectionName);
		}
		CreateCollectionOptions options = new CreateCollectionOptions
		{
			TimeSeriesOptions = new TimeSeriesOptions("timestamp", "driver_license")
		};
		Program.mongoDb.CreateCollection(collectionName, options);
		Program.WriteLine("Time series collection `" + collectionName + "` created");
		IMongoCollection<ZDriver> collection = Program.mongoDb.GetCollection<ZDriver>(collectionName);
		IndexKeysDefinition<ZDriver> indexKeys = Builders<ZDriver>.IndexKeys.Ascending((ZDriver z) => z.driver_license).Descending((ZDriver z) => z.timestamp);
		CreateIndexModel<ZDriver> indexModel = new CreateIndexModel<ZDriver>(indexKeys);
		collection.Indexes.CreateOne(indexModel);
		Program.WriteLine("Index on driver_license and timestamp created for `" + collectionName + "`");
		return collection;
	}

	public static List<ZData> GetZdataByDeviceIdAndTimeRange(long device_id, DateTime from, DateTime to)
	{
		List<ZData> result = new List<ZData>();
		DateTime date = from.Date;
		while (date <= to.Date)
		{
			string collectionName = "tbl_zdata_" + date.ToString("yyyyMMdd");
			try
			{
				IMongoCollection<ZData> collection = Program.mongoDb.GetCollection<ZData>(collectionName);
				FilterDefinition<ZData> filter = Builders<ZData>.Filter.And(Builders<ZData>.Filter.Eq((ZData z) => z.device_id, device_id), Builders<ZData>.Filter.Gte((ZData z) => z.timestamp, from), Builders<ZData>.Filter.Lte((ZData z) => z.timestamp, to));
				result.AddRange(collection.Find(filter).ToList());
			}
			catch (Exception ex)
			{
				Logger.PrintError("Error getting ZData from collection `" + collectionName + "`: " + ex.Message);
			}
			date = date.AddDays(1.0);
		}
		return result.OrderBy((ZData z) => z.timestamp).ToList();
	}

	public static IMongoCollection<DriverViolation> CreateTimeSeriesDriverViolationsCollectionIfNotExists()
	{
		string collectionName = "tbl_driver_violations";
		List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
		if (collectionList.Contains(collectionName))
		{
			Program.WriteLine("Time series collection `tbl_driver_violations` already exists!");
			return Program.mongoDb.GetCollection<DriverViolation>(collectionName);
		}
		CreateCollectionOptions options = new CreateCollectionOptions
		{
			TimeSeriesOptions = new TimeSeriesOptions("timestamp", "driver_license")
		};
		Program.mongoDb.CreateCollection(collectionName, options);
		Program.WriteLine("Time series collection `" + collectionName + "` created");
		IMongoCollection<DriverViolation> collection = Program.mongoDb.GetCollection<DriverViolation>(collectionName);
		IndexKeysDefinition<DriverViolation> indexKeys = Builders<DriverViolation>.IndexKeys.Ascending((DriverViolation d) => d.driver_license).Ascending((DriverViolation d) => d.device_id).Descending((DriverViolation d) => d.timestamp);
		CreateIndexModel<DriverViolation> indexModel = new CreateIndexModel<DriverViolation>(indexKeys);
		collection.Indexes.CreateOne(indexModel);
		Program.WriteLine("Index on driver_license, device_id and timestamp created for `" + collectionName + "`");
		return collection;
	}
}
