using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Driver;
using MySqlConnector;
using Newtonsoft.Json;
using VNET_AT_Backend.Connectors;
using VNET_AT_Backend.DAO;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.Common;
using VNET_AT_Backend.Models.DeviceData;
using VNET_AT_Backend.Models.Others;
using VNET_AT_Backend.Processors.Aithings;
using VNET_AT_Backend.Processors.Concox7878;
using VNET_AT_Backend.Processors.Concox7878.EV04;
using VNET_AT_Backend.Processors.Concox7878.Protrack;
using VNET_AT_Backend.Processors.Kafka;
using VNET_AT_Backend.Processors.RabbitMQ;
using VNET_AT_Backend.Processors.TCT;
using VNET_AT_Backend.Processors.Trackingvn;
using VNET_AT_Backend.Processors.VNETGPS.Smbox;
using VNET_AT_Backend.Processors.VNETGPS.TG102;
using VNET_AT_Backend.TransferModule.C08;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Main;

public class JobSchedule
{
	public static Dictionary<string, Task> taskList = new Dictionary<string, Task>();

	public static void Init()
	{
		taskList.Add("database-upsert", new Task(DatabaseUpsert));
		taskList.Add("database-upsert-history", new Task(DatabaseUpsertHistory));
		taskList.Add("database-upsert-mysql", new Task(DatabaseUpsertMysql));
		taskList.Add("load-device-state", new Task(LoadDeviceStateFromDB));
		taskList.Add("load-driver-rfid-cache", new Task(DriverRfidCache.LoadFromDB));
		taskList.Add("database-upsert-lastdata", new Task(DatabaseUpsertLastData));
		taskList.Add("database-upsert-driver-lastdata", new Task(DatabaseUpsertDriverData));
		taskList.Add("database-insert-driver-violations", new Task(DatabaseInsertDriverViolations));
		if (!Program.mqtt_disable)
		{
			taskList.Add("check-mqtt", new Task(CheckMQTT));
		}
		taskList.Add("update-device-state", new Task(CheckAndUpdateDeviceState));
		taskList.Add("database-update", new Task(UpdateDatabaseFrombackupFile));
		taskList.Add("schedule-log", new Task(PrintScheduleLog));
		taskList.Add("database-upsert-storageid", new Task(DatabaseUpsertStorageId));
		taskList.Add("disable-view-log", new Task(DisableViewLog));
		taskList.Add("delete-outdate-collections", new Task(DeleteOutdateCollections));
		taskList.Add("process-aithings-history", new Task(ProcessAithingsHistoryPool));
		taskList.Add("process-kafka-history", new Task(ProcessKafkaHistoryPool));
		taskList.Add("process-ev04-history", new Task(ProcessEV04HistoryPool));
		taskList.Add("process-protrack-history", new Task(ProcessProtrackHistoryPool));
		taskList.Add("process-smbox-history", new Task(ProcessSmboxHistoryPool));
		taskList.Add("process-tct-history", new Task(ProcessTCTHistoryPool));
		taskList.Add("process-trackingvn-history", new Task(ProcessTrackingvnHistoryPool));
		taskList.Add("process-wetrack-history", new Task(ProcessWetrackHistoryPool));
		taskList.Add("process-rabbit-history", new Task(ProcessRabbitHistoryPool));
		taskList.Add("process-tg102-history", new Task(ProcessTG102HistoryPool));
		taskList.Add("cleanup-aithings-history", new Task(AithingsHistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-kafka-history", new Task(KafkaHistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-ev04-history", new Task(EV04HistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-protrack-history", new Task(ProtrackHistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-smbox-history", new Task(SmboxHistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-tct-history", new Task(TCTHistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-trackingvn-history", new Task(TrackingvnHistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-wetrack-history", new Task(WetrackHistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-rabbit-history", new Task(RabbitHistoryPool.CleanupIdleEntries));
		taskList.Add("cleanup-tg102-history", new Task(TG102HistoryPool.CleanupIdleEntries));
		taskList.Add("tcp-connection-status-snapshot", new Task(TcpConnectionStats.RefreshSnapshot));
		taskList.Add("tcp-os-status-snapshot", new Task(TcpOsSocketStats.RefreshSnapshot));
		taskList.Add("cleanup-idle-tcp-connections", new Task(TcpIdleConnectionReaper.Run));
	}

	public static void RunTask(string taskname)
	{
		// Được Program.TimerAction gọi mỗi giây cho từng task đang KHÔNG ở trạng thái Running.
		// Mỗi case = điều kiện thời gian (giờ máy) -> chạy task trên ThreadPool.
		// (Viết lại từ switch-theo-độ-dài-chuỗi do ILSpy sinh ra; lịch chạy giữ nguyên 100%.)
		DateTime now = DateTime.Now;
		switch (taskname)
		{
		// ---- Ghi dữ liệu xuống DB ----
		case "database-upsert": // mỗi 2s: zdata/zspeed realtime -> MongoDB (+C08)
			if (now.Second % 2 == 0)
			{
				taskList[taskname] = Task.Run((Action)DatabaseUpsert);
			}
			break;
		case "database-upsert-history": // mỗi 10s (giây x3): zdata/zspeed lịch sử -> MongoDB
			if (now.Second % 10 == 3)
			{
				taskList[taskname] = Task.Run((Action)DatabaseUpsertHistory);
			}
			break;
		case "database-upsert-mysql": // mỗi 10s (giây x7): query SIM/VIN/DRIVER -> MySQL
			if (now.Second % 10 == 7)
			{
				taskList[taskname] = Task.Run((Action)DatabaseUpsertMysql);
			}
			break;
		case "database-upsert-lastdata": // mỗi 10s (giây x5): tbl_lastdata_topgps
			if (now.Second % 10 == 5)
			{
				taskList[taskname] = Task.Run((Action)DatabaseUpsertLastData);
			}
			break;
		case "database-upsert-driver-lastdata": // mỗi 10s: tbl_driver_logout + Mongo zdriver
			if (now.Second % 10 == 0)
			{
				taskList[taskname] = Task.Run((Action)DatabaseUpsertDriverData);
			}
			break;
		case "database-insert-driver-violations": // mỗi 10s: Mongo driver violations
			if (now.Second % 10 == 0)
			{
				taskList[taskname] = Task.Run((Action)DatabaseInsertDriverViolations);
			}
			break;
		case "database-upsert-storageid": // mỗi 30s: tbl_devices.storage_id
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)DatabaseUpsertStorageId);
			}
			break;
		case "database-update": // phút 15 mỗi giờ: import file .sql từ DB_UPDATE_PATH
			if (now.Minute == 15 && now.Second == 0)
			{
				taskList[taskname] = Task.Run((Action)UpdateDatabaseFrombackupFile);
			}
			break;
		case "delete-outdate-collections": // 03:00:00 hằng ngày
			if (now.Hour == 3 && now.Minute == 0 && now.Second == 0)
			{
				taskList[taskname] = Task.Run((Action)DeleteOutdateCollections);
			}
			break;
		// ---- Đồng bộ trạng thái / cache ----
		case "load-device-state": // phút chẵn, giây 5 và 35: đồng bộ tbl_devices -> RAM
			if (now.Minute % 2 == 0 && now.Second % 30 == 5)
			{
				taskList[taskname] = Task.Run((Action)LoadDeviceStateFromDB);
			}
			break;
		case "load-driver-rfid-cache": // phút lẻ, giây 25
			if (now.Minute % 2 == 1 && now.Second == 25)
			{
				taskList[taskname] = Task.Run((Action)DriverRfidCache.LoadFromDB);
			}
			break;
		case "update-device-state": // mỗi 10s (giây x7): đánh dấu LOST_GPRS
			if (now.Second % 10 == 7)
			{
				taskList[taskname] = Task.Run((Action)CheckAndUpdateDeviceState);
			}
			break;
		case "disable-view-log": // mỗi 30 phút: tắt IsLog đã bật quá 1 ngày
			if (now.Minute % 30 == 0 && now.Second == 0)
			{
				taskList[taskname] = Task.Run((Action)DisableViewLog);
			}
			break;
		case "check-mqtt": // chỉ đăng ký khi mqtt_disable = false
			if (now.Second % 10 == 0)
			{
				taskList[taskname] = Task.Run((Action)CheckMQTT);
			}
			break;
		case "schedule-log":
			if (now.Second % 10 == 0)
			{
				taskList[taskname] = Task.Run((Action)PrintScheduleLog);
			}
			break;
		case "tct-connect": // KHÔNG được đăng ký trong Init -> hiện không chạy
			if (now.Second % 10 == 2)
			{
				taskList[taskname] = Task.Run((Action)GetTCTTrackingData);
			}
			break;
		case "trackingvn-connect": // KHÔNG được đăng ký trong Init -> hiện không chạy
			if (now.Second % 10 == 8)
			{
				taskList[taskname] = Task.Run((Action)GetTrackingvnData);
			}
			break;
		// ---- Xử lý history pool (gói đến trễ): mỗi 30s ----
		case "process-aithings-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessAithingsHistoryPool);
			}
			break;
		case "process-kafka-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessKafkaHistoryPool);
			}
			break;
		case "process-ev04-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessEV04HistoryPool);
			}
			break;
		case "process-protrack-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessProtrackHistoryPool);
			}
			break;
		case "process-smbox-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessSmboxHistoryPool);
			}
			break;
		case "process-tct-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessTCTHistoryPool);
			}
			break;
		case "process-trackingvn-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessTrackingvnHistoryPool);
			}
			break;
		case "process-wetrack-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessWetrackHistoryPool);
			}
			break;
		case "process-rabbit-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessRabbitHistoryPool);
			}
			break;
		case "process-tg102-history":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)ProcessTG102HistoryPool);
			}
			break;
		// ---- Dọn entry rỗng trong history pool: mỗi 5 phút, lệch giây ----
		case "cleanup-smbox-history":
			if (now.Minute % 5 == 0 && now.Second == 0)
			{
				taskList[taskname] = Task.Run((Action)SmboxHistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-tct-history":
			if (now.Minute % 5 == 0 && now.Second == 5)
			{
				taskList[taskname] = Task.Run((Action)TCTHistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-trackingvn-history":
			if (now.Minute % 5 == 0 && now.Second == 10)
			{
				taskList[taskname] = Task.Run((Action)TrackingvnHistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-aithings-history":
			if (now.Minute % 5 == 0 && now.Second == 15)
			{
				taskList[taskname] = Task.Run((Action)AithingsHistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-wetrack-history":
			if (now.Minute % 5 == 0 && now.Second == 20)
			{
				taskList[taskname] = Task.Run((Action)WetrackHistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-rabbit-history":
			if (now.Minute % 5 == 0 && now.Second == 25)
			{
				taskList[taskname] = Task.Run((Action)RabbitHistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-ev04-history":
			if (now.Minute % 5 == 0 && now.Second == 30)
			{
				taskList[taskname] = Task.Run((Action)EV04HistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-protrack-history":
			if (now.Minute % 5 == 0 && now.Second == 35)
			{
				taskList[taskname] = Task.Run((Action)ProtrackHistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-tg102-history":
			if (now.Minute % 5 == 0 && now.Second == 35)
			{
				taskList[taskname] = Task.Run((Action)TG102HistoryPool.CleanupIdleEntries);
			}
			break;
		case "cleanup-kafka-history":
			if (now.Minute % 5 == 0 && now.Second == 45)
			{
				taskList[taskname] = Task.Run((Action)KafkaHistoryPool.CleanupIdleEntries);
			}
			break;
		// ---- Giám sát TCP ----
		case "tcp-connection-status-snapshot":
			if (now.Second % 10 == 0)
			{
				taskList[taskname] = Task.Run((Action)TcpConnectionStats.RefreshSnapshot);
			}
			break;
		case "tcp-os-status-snapshot":
			if (now.Second % 30 == 0)
			{
				taskList[taskname] = Task.Run((Action)TcpOsSocketStats.RefreshSnapshot);
			}
			break;
		case "cleanup-idle-tcp-connections": // đóng kết nối TCP idle
			if (now.Minute % 5 == 0 && now.Second == 50)
			{
				taskList[taskname] = Task.Run((Action)TcpIdleConnectionReaper.Run);
			}
			break;
		}
	}

	public static void DisableViewLog()
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		foreach (var (_, device) in DataPool.listDevices)
		{
			if (device.IsLog == 1 && device.LastTimeViewLog.HasValue && gmt7Now - device.LastTimeViewLog.Value > TimeSpan.FromDays(1.0))
			{
				device.DeactiveViewLog();
			}
		}
	}

	public static void CheckMQTT()
	{
		if (!Program.mqtt.connected && !Program.mqtt_disable)
		{
			Program.mqtt.subscribe();
		}
	}

	public static async void DatabaseUpsert()
	{
		Stopwatch watch = Stopwatch.StartNew();
		int zdata_count = 0;
		int zspeed_count = 0;
		Dictionary<string, int> currentLogInfo = JsonConvert.DeserializeObject<Dictionary<string, int>>(JsonConvert.SerializeObject(DataPool.systemLogInfo));
		ProcessorPacketRateStats.RecordSample(currentLogInfo);
		Logger.ClearSystemLogInfo();
		try
		{
			Dictionary<long, List<DeviceInfo>> deviceDatas = DataPool.TakeQueueDeviceData();
			Dictionary<DateTime, List<ZData>> zdatas_by_date = new Dictionary<DateTime, List<ZData>>();
			Dictionary<DateTime, List<ZSpeed>> zspeeds_by_date = new Dictionary<DateTime, List<ZSpeed>>();
			List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
			InsertManyOptions options = new InsertManyOptions
			{
				IsOrdered = false
			};
			List<long> ids = deviceDatas.Keys.ToList();
			for (int l = 0; l < ids.Count; l++)
			{
				long deviceID = ids[l];
				List<DeviceInfo> points = deviceDatas[deviceID].ToList();
				if (points.Count == 0)
				{
					continue;
				}
				_ = DataPool.listDevices[deviceID];
				for (int j = 0; j < points.Count; j++)
				{
					DeviceInfo point = points[j];
					using (List<Constants.PackageType>.Enumerator enumerator = point.PackageTypes.GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							switch (enumerator.Current)
							{
							case Constants.PackageType.SIM:
							{
								ZSim zsim = new ZSim(point);
								string query2 = zsim.ToUpdateSimStatusQuery();
								if (!string.IsNullOrEmpty(query2))
								{
									DataPool.PushMysqlQueryToQueue("ZSIM", point.Id, query2);
								}
								break;
							}
							case Constants.PackageType.OBD:
							{
								string queryVin = point.ToSQLUpdateVinNumber();
								if (!string.IsNullOrEmpty(queryVin))
								{
									DataPool.PushMysqlQueryToQueue("VIN", point.Id, queryVin);
								}
								break;
							}
							}
						}
					}
					if (point.IsInsertZdata)
					{
						ZData zdata = new ZData(point);
						if (zdata.latitude != 0.0 && zdata.longitude != 0.0)
						{
							if (!zdatas_by_date.ContainsKey(zdata.timestamp.Date))
							{
								zdatas_by_date[zdata.timestamp.Date] = new List<ZData>();
							}
							zdatas_by_date[zdata.timestamp.Date].Add(zdata);
						}
						else
						{
							Console.WriteLine("ZData of IMEI `" + zdata.device_imei + " ` ignore with lat or lon = 0");
						}
					}
					if (point.PackageTypes.Contains(Constants.PackageType.Speed))
					{
						ZSpeed zspeed = new ZSpeed(point);
						if (zspeed.latitude != 0.0 && zspeed.longitude != 0.0)
						{
							if (!zspeeds_by_date.ContainsKey(zspeed.timestamp.Date))
							{
								zspeeds_by_date[zspeed.timestamp.Date] = new List<ZSpeed>();
							}
							zspeeds_by_date[zspeed.timestamp.Date].Add(zspeed);
						}
						else
						{
							Console.WriteLine("ZSpeed of IMEI `" + zspeed.device_imei + " ` ignore with lat or lon = 0");
						}
					}
					if (point.IsUpsertDriverInfo)
					{
						string query = point.ToUpsertDriverInfoQuery();
						if (!string.IsNullOrEmpty(query))
						{
							DataPool.PushMysqlQueryToQueue("DRIVER", point.Id, query);
						}
					}
				}
			}
			try
			{
				List<DateTime> dates = zdatas_by_date.Keys.ToList();
				for (int i = 0; i < dates.Count; i++)
				{
					DateTime date = dates[i];
					List<ZData> zdatas = zdatas_by_date[date];
					if (zdatas.Count == 0)
					{
						continue;
					}
					string collectionName2 = "tbl_zdata_" + date.ToString("yyyyMMdd");
					IMongoCollection<ZData> collection2 = (IMongoCollection<ZData>)(collectionList.Contains(collectionName2) ? ((object)Program.mongoDb.GetCollection<ZData>(collectionName2)) : ((object)MongoDbCommon.CreateTimeSeriesZdataCollectionByDate(date)));
					if (collection2 != null)
					{
						await collection2.InsertManyAsync(zdatas, options);
						if (C08TransferService.IsEnabled)
						{
							C08TransferService.SafeFireAndForget(C08TransferService.SendGshtBatchAsync(zdatas));
						}
					}
					else
					{
						Logger.PrintError("Create collection " + collectionName2 + " failed or collection NotFound, please check MongoDB connection!");
					}
					zdata_count += zdatas.Count;
				}
			}
			catch (Exception ex3)
			{
				Logger.PrintError("> DatabaseUpsert (Date Zdata) error: " + ex3.Message);
			}
			try
			{
				List<DateTime> dates = zspeeds_by_date.Keys.ToList();
				for (int i = 0; i < dates.Count; i++)
				{
					DateTime date2 = dates[i];
					List<ZSpeed> zspeeds = zspeeds_by_date[date2];
					if (zspeeds.Count != 0)
					{
						string collectionName = "tbl_zspeed_" + date2.ToString("yyyyMMdd");
						IMongoCollection<ZSpeed> collection = (IMongoCollection<ZSpeed>)(collectionList.Contains(collectionName) ? ((object)Program.mongoDb.GetCollection<ZSpeed>(collectionName)) : ((object)MongoDbCommon.CreateTimeSeriesZspeedCollectionByDate(date2)));
						if (collection != null)
						{
							await collection.InsertManyAsync(zspeeds, options);
						}
						else
						{
							Logger.PrintError("Create collection " + collectionName + " failed or collection NotFound, please check MongoDB connection!");
						}
						zspeed_count += zspeeds.Count;
					}
				}
			}
			catch (Exception ex2)
			{
				Logger.PrintError("> DatabaseUpsert (Date Zspeed) error: " + ex2.Message);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("> DatabaseUpsert (MongoDB) error: " + ex.Message);
			Logger.WriteErrorLog("> DatabaseUpsert (MongoDB) error: " + ex.ToString());
		}
		watch.Stop();
		if (zspeed_count + zdata_count > 0)
		{
			string log = "Pushed " + zdata_count + " zdata| " + zspeed_count + " zspeed| to database after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " (s)";
			Logger.PrintSystemLogInfoInfo(currentLogInfo, log);
		}
	}

	public static void DatabaseUpsertHistory()
	{
		Stopwatch watch = Stopwatch.StartNew();
		int zdata_count = 0;
		int zspeed_count = 0;
		Dictionary<long, List<DeviceInfo>> deviceDatas = DataPool.TakeQueueDeviceHistoryData();
		try
		{
			Dictionary<DateTime, List<ZData>> zdatas_by_date = new Dictionary<DateTime, List<ZData>>();
			Dictionary<DateTime, List<ZSpeed>> zspeeds_by_date = new Dictionary<DateTime, List<ZSpeed>>();
			List<string> collectionList = Program.mongoDb.ListCollectionNames().ToList();
			InsertManyOptions options = new InsertManyOptions
			{
				IsOrdered = false
			};
			List<long> ids = deviceDatas.Keys.ToList();
			for (int l = 0; l < ids.Count; l++)
			{
				long deviceID = ids[l];
				List<DeviceInfo> points = deviceDatas[deviceID].ToList();
				if (points.Count == 0)
				{
					continue;
				}
				DeviceInfo instance = DataPool.listDevices[deviceID];
				for (int i = 0; i < points.Count; i++)
				{
					DeviceInfo point = points[i];
					using (List<Constants.PackageType>.Enumerator enumerator = point.PackageTypes.GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							switch (enumerator.Current)
							{
							case Constants.PackageType.SIM:
							{
								ZSim zsim = new ZSim(point);
								string query2 = zsim.ToUpdateSimStatusQuery();
								if (!string.IsNullOrEmpty(query2))
								{
									DataPool.PushMysqlQueryToQueue("ZSIM", point.Id, query2);
								}
								break;
							}
							case Constants.PackageType.OBD:
							{
								string queryVin = point.ToSQLUpdateVinNumber();
								if (!string.IsNullOrEmpty(queryVin))
								{
									DataPool.PushMysqlQueryToQueue("VIN", point.Id, queryVin);
								}
								break;
							}
							}
						}
					}
					if (point.IsInsertZdata)
					{
						ZData zdata = new ZData(point, isHistory: true);
						if (zdata.latitude != 0.0 && zdata.longitude != 0.0)
						{
							if (!zdatas_by_date.ContainsKey(zdata.timestamp.Date))
							{
								zdatas_by_date[zdata.timestamp.Date] = new List<ZData>();
							}
							zdatas_by_date[zdata.timestamp.Date].Add(zdata);
						}
						else
						{
							Console.WriteLine("ZData of IMEI `" + zdata.device_imei + " ` ignore with lat or lon = 0");
						}
					}
					if (point.PackageTypes.Contains(Constants.PackageType.Speed))
					{
						ZSpeed zspeed = new ZSpeed(point);
						if (zspeed.latitude != 0.0 && zspeed.longitude != 0.0)
						{
							if (!zspeeds_by_date.ContainsKey(zspeed.timestamp.Date))
							{
								zspeeds_by_date[zspeed.timestamp.Date] = new List<ZSpeed>();
							}
							zspeeds_by_date[zspeed.timestamp.Date].Add(zspeed);
						}
						else
						{
							Console.WriteLine("ZSpeed of IMEI `" + zspeed.device_imei + " ` ignore with lat or lon = 0");
						}
					}
					if (point.IsUpsertDriverInfo)
					{
						string query = point.ToUpsertDriverInfoQuery();
						if (!string.IsNullOrEmpty(query))
						{
							DataPool.PushMysqlQueryToQueue("DRIVER", point.Id, query);
						}
					}
				}
			}
			try
			{
				List<DateTime> dates2 = zdatas_by_date.Keys.ToList();
				for (int k = 0; k < dates2.Count; k++)
				{
					DateTime date2 = dates2[k];
					List<ZData> zdatas = zdatas_by_date[date2];
					if (zdatas.Count != 0)
					{
						IMongoCollection<ZData> collection2 = null;
						string collectionName2 = "tbl_zdata_" + date2.ToString("yyyyMMdd");
						collection2 = (IMongoCollection<ZData>)(collectionList.Contains(collectionName2) ? ((object)Program.mongoDb.GetCollection<ZData>(collectionName2)) : ((object)MongoDbCommon.CreateTimeSeriesZdataCollectionByDate(date2)));
						if (collection2 != null)
						{
							collection2.InsertMany(zdatas, options);
						}
						else
						{
							Logger.PrintError("Create collection " + collectionName2 + " failed or collection NotFound, please check MongoDB connection!");
						}
						zdata_count += zdatas.Count;
					}
				}
			}
			catch (Exception ex3)
			{
				Logger.PrintError("> DatabaseUpsert (Date Zdata) error: " + ex3.Message);
			}
			try
			{
				List<DateTime> dates = zspeeds_by_date.Keys.ToList();
				for (int j = 0; j < dates.Count; j++)
				{
					DateTime date = dates[j];
					List<ZSpeed> zspeeds = zspeeds_by_date[date];
					if (zspeeds.Count != 0)
					{
						IMongoCollection<ZSpeed> collection = null;
						string collectionName = "tbl_zspeed_" + date.ToString("yyyyMMdd");
						collection = (IMongoCollection<ZSpeed>)(collectionList.Contains(collectionName) ? ((object)Program.mongoDb.GetCollection<ZSpeed>(collectionName)) : ((object)MongoDbCommon.CreateTimeSeriesZspeedCollectionByDate(date)));
						if (collection != null)
						{
							collection.InsertMany(zspeeds, options);
						}
						else
						{
							Logger.PrintError("Create collection " + collectionName + " failed or collection NotFound, please check MongoDB connection!");
						}
						zspeed_count += zspeeds.Count;
					}
				}
			}
			catch (Exception ex2)
			{
				Logger.PrintError("> DatabaseUpsert (Date Zspeed) error: " + ex2.Message);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("> DatabaseUpsert (MongoDB) error: " + ex.Message);
			Logger.WriteErrorLog("> DatabaseUpsert (MongoDB) error: " + ex.ToString());
		}
		watch.Stop();
		if (zspeed_count + zdata_count > 0)
		{
			string log = "Pushed **HISTORY** " + zdata_count + " zdata| " + zspeed_count + " zspeed| to database after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " (s)";
			Console.ForegroundColor = ConsoleColor.Yellow;
			Program.WriteLine(log);
			Console.ForegroundColor = ConsoleColor.White;
		}
	}

	public static void DatabaseUpsertMysql()
	{
		Dictionary<string, List<string>> query_rows = DataPool.TakeMysqlQueryFromQueue();
		if (query_rows.Count <= 0)
		{
			return;
		}
		string log = "Pushed ";
		Stopwatch watch = Stopwatch.StartNew();
		foreach (var (type, queries) in query_rows)
		{
			if (queries.Count != 0)
			{
				MysqlCommon.ExecuteMySqlQueryRows(type, queries);
				log = log + queries.Count + " " + type + "| ";
			}
		}
		watch.Stop();
		log = log + "to database after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " (s)";
		Console.ForegroundColor = ConsoleColor.Yellow;
		Program.WriteLine(log);
		Console.ForegroundColor = ConsoleColor.White;
	}

	public static void DatabaseUpsertLastData()
	{
		Stopwatch watch = Stopwatch.StartNew();
		List<string> query_rows = DataPool.TakeDeviceQueryNeedtoUpdate();
		if (query_rows.Count == 0)
		{
			return;
		}
		using (MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
		{
			connection.Open();
			MySqlTransaction myTrans = connection.BeginTransaction();
			MySqlCommand command = new MySqlCommand();
			command.Connection = connection;
			command.Transaction = myTrans;
			command.CommandType = CommandType.Text;
			CultureInfo info = CultureInfo.InvariantCulture;
			try
			{
				List<string> rows = new List<string>();
				for (int i = 0; i < query_rows.Count; i++)
				{
					string query = query_rows[i];
					rows.Add(query);
					if (rows.Count >= 5000 || i == query_rows.Count - 1)
					{
						StringBuilder sCommand = new StringBuilder("INSERT INTO `tbl_lastdata_topgps` (device_id, device_imei, user_id, username, timestamp_utc, updatetime_utc, trktime, updatetime, latitude, longitude, altitude, satellites, speed, direction, address, gsm_signal, gsm_level, input1, input2, input3, input4, input5, input6, input7, input8, input9, input10, input11, input12, input13, input14, input15, odo1, odo2, odo3, odo4, odo5, power_out_status, power_voltage, battery_voltage, battery_percent, battery_level, battery_ischarged, memory_type, memory_status, device_temperature, device_uptime, status, status_duration, today_distance, today_move_duration, today_driving_total, today_driving_current, today_driving_over4h, last_time_driving, week_driving_total, today_stop_count, today_number_speed_violations, input, mileage, drivercode, pre_drivercode, geofence_id, history_speed, driver_name, today_engine_on, today_engine_on_stop, start_status_ts, start_engine_on_stop_ts, history_transfering, need_firmware_update, last_recalculate_today_stats, rfid_tag) VALUES ");
						sCommand.Append(string.Join(",", rows));
						sCommand.Append(" ON DUPLICATE KEY UPDATE device_imei = VALUES(device_imei), user_id = VALUES(user_id), username = VALUES(username), timestamp_utc = VALUES(timestamp_utc), updatetime_utc = VALUES(updatetime_utc), trktime = VALUES(trktime), updatetime = VALUES(updatetime), latitude = VALUES(latitude), longitude = VALUES(longitude), altitude = VALUES(altitude), satellites = VALUES(satellites), speed = VALUES(speed), direction = VALUES(direction), address = VALUES(address), gsm_signal = VALUES(gsm_signal), gsm_level = VALUES(gsm_level), input1 = VALUES(input1), input2 = VALUES(input2), input3 = VALUES(input3), input4 = VALUES(input4), input5 = VALUES(input5), input6 = VALUES(input6), input7 = VALUES(input7), input8 = VALUES(input8), input9 = VALUES(input9), input10 = VALUES(input10), input11 = VALUES(input11), input12 = VALUES(input12), input13 = VALUES(input13), input14 = VALUES(input14), input15 = VALUES(input15), odo1 = VALUES(odo1), odo2 = VALUES(odo2), odo3 = VALUES(odo3), odo4 = VALUES(odo4), odo5 = VALUES(odo5), power_out_status = VALUES(power_out_status), power_voltage = VALUES(power_voltage), battery_voltage = VALUES(battery_voltage), battery_percent = VALUES(battery_percent), battery_level = VALUES(battery_level), battery_ischarged = VALUES(battery_ischarged), memory_type = VALUES(memory_type), memory_status = VALUES(memory_status), device_temperature = VALUES(device_temperature), device_uptime = VALUES(device_uptime), status = VALUES(status), status_duration = VALUES(status_duration), today_distance = VALUES(today_distance), today_move_duration = VALUES(today_move_duration), today_driving_total = VALUES(today_driving_total), today_driving_current = VALUES(today_driving_current), today_driving_over4h = VALUES(today_driving_over4h), last_time_driving = VALUES(last_time_driving), week_driving_total = VALUES(week_driving_total), today_stop_count = VALUES(today_stop_count), today_number_speed_violations = VALUES(today_number_speed_violations), input = VALUES(`input`), mileage = VALUES(mileage), drivercode = VALUES(drivercode), pre_drivercode = VALUES(pre_drivercode), geofence_id = VALUES(geofence_id), history_speed = VALUES(history_speed), driver_name = VALUES(driver_name), today_engine_on = VALUES(today_engine_on), today_engine_on_stop = VALUES(today_engine_on_stop), start_status_ts = VALUES(start_status_ts), start_engine_on_stop_ts = VALUES(start_engine_on_stop_ts), history_transfering = VALUES(history_transfering), need_firmware_update = VALUES(need_firmware_update), last_recalculate_today_stats = VALUES(last_recalculate_today_stats), rfid_tag = VALUES(rfid_tag);");
						command.CommandText = sCommand.ToString();
						command.ExecuteNonQuery();
						rows.Clear();
					}
				}
				myTrans.Commit();
			}
			catch (Exception ex)
			{
				Logger.PrintError("> DatabaseUpsertLastData error: " + ex.ToString());
			}
		}
		watch.Stop();
		if (query_rows.Count > 0)
		{
			Logger.PrintLog("DatabaseUpsertLastData done with " + query_rows.Count + " device after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " (s)", ConsoleColor.Cyan);
		}
	}

	public static void DatabaseUpsertDriverData()
	{
		Stopwatch watch = Stopwatch.StartNew();
		DriverUpdateModel updater = DataPool.TakeDriverUpdateModel();
		if (updater.driver_lastdata_queries.Count != 0)
		{
			using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			connection.Open();
			MySqlTransaction myTrans = connection.BeginTransaction();
			MySqlCommand command = new MySqlCommand();
			command.Connection = connection;
			command.Transaction = myTrans;
			command.CommandType = CommandType.Text;
			CultureInfo info = CultureInfo.InvariantCulture;
			try
			{
				List<string> rows = new List<string>();
				for (int i = 0; i < updater.driver_lastdata_queries.Count; i++)
				{
					string query = updater.driver_lastdata_queries[i];
					rows.Add(query);
					if (rows.Count >= 5000 || i == updater.driver_lastdata_queries.Count - 1)
					{
						StringBuilder sCommand = new StringBuilder("INSERT INTO `tbl_driver_logout` (`driver_license`,`driver_name`,`lasttime_driving_utc`,`current_driving_time`,`today_driving_time`,`is_driving_over4h`,`today_drivingover4h_no`,`today_drivingover4h_time`,`week_driving_time`,`rfid_tag`,`previous_driver_license`,`last_login_at`,`last_logout_at`) VALUES ");
						sCommand.Append(string.Join(",", rows));
						sCommand.Append(" ON DUPLICATE KEY UPDATE driver_name = VALUES(driver_name), lasttime_driving_utc = VALUES(lasttime_driving_utc), current_driving_time = VALUES(current_driving_time), today_driving_time = VALUES(today_driving_time), is_driving_over4h = VALUES(is_driving_over4h), today_drivingover4h_no = VALUES(today_drivingover4h_no), today_drivingover4h_time = VALUES(today_drivingover4h_time), week_driving_time = VALUES(week_driving_time), rfid_tag = VALUES(rfid_tag), previous_driver_license = VALUES(previous_driver_license), last_login_at = VALUES(last_login_at), last_logout_at = VALUES(last_logout_at);");
						command.CommandText = sCommand.ToString();
						command.ExecuteNonQuery();
						rows.Clear();
					}
				}
				myTrans.Commit();
			}
			catch (Exception ex2)
			{
				Logger.PrintError("> DatabaseUpsertDriverLastData (MySQL) error: " + ex2.ToString());
			}
		}
		if (updater.zdrivers.Count != 0)
		{
			try
			{
				if (Program.mongoZDriverCollection != null)
				{
					Program.mongoZDriverCollection.InsertMany(updater.zdrivers);
					if (C08TransferService.IsEnabled)
					{
						C08TransferService.SafeFireAndForget(C08TransferService.SendDriverBatchAsync(updater.zdrivers));
					}
				}
				else
				{
					Logger.PrintError("Create collection tbl_zdriver failed or collection NotFound, please check MongoDB connection!");
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError("> DatabaseUpsertDriverData (MongoDB) error: " + ex.Message);
			}
		}
		watch.Stop();
		if (updater.driver_lastdata_queries.Count > 0 || updater.zdrivers.Count > 0)
		{
			Logger.PrintLog("DatabaseUpsertDriverData done with " + updater.driver_lastdata_queries.Count + " queries and " + updater.zdrivers.Count + " zdrivers after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " (s)", ConsoleColor.Cyan);
		}
	}

	public static void DatabaseInsertDriverViolations()
	{
		List<DriverViolation> violations = DataPool.TakeDriverViolations();
		if (violations.Count == 0)
		{
			return;
		}
		Stopwatch watch = Stopwatch.StartNew();
		try
		{
			if (Program.mongoDriverViolationsCollection != null)
			{
				Program.mongoDriverViolationsCollection.InsertMany(violations);
			}
			else
			{
				Logger.PrintError("mongoDriverViolationsCollection is null, please check MongoDB connection!");
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("> DatabaseInsertDriverViolations (MongoDB) error: " + ex.Message);
		}
		watch.Stop();
		Logger.PrintLog("DatabaseInsertDriverViolations done with " + violations.Count + " records after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " (s)", ConsoleColor.Cyan);
	}

	public static void DatabaseUpsertStorageId()
	{
		int totalUpdated = 0;
		int totalScanned = 0;
		try
		{
			using (MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
			{
				connection.Open();
				MySqlCommand command = new MySqlCommand();
				command.Connection = connection;
				command.CommandType = CommandType.Text;
				command.CommandText = "UPDATE tbl_devices SET storage_id = @storage_id WHERE id = @id;";
				MySqlParameter storageIdParam = command.Parameters.Add("@storage_id", MySqlDbType.Int32);
				MySqlParameter idParam = command.Parameters.Add("@id", MySqlDbType.Int64);
				List<(DeviceInfo, long, int)> batch = new List<(DeviceInfo, long, int)>(100);
				foreach (DeviceInfo device in DataPool.listDevices.Values)
				{
					lock (device)
					{
						if (device.is_changed_storageid == 1)
						{
							batch.Add((device, device.Id, device.StorageId));
							device.is_changed_storageid = 0;
						}
					}
					if (batch.Count >= 100)
					{
						totalScanned += batch.Count;
						totalUpdated += FlushStorageIdBatch(connection, command, storageIdParam, idParam, batch);
						batch.Clear();
					}
				}
				if (batch.Count > 0)
				{
					totalScanned += batch.Count;
					totalUpdated += FlushStorageIdBatch(connection, command, storageIdParam, idParam, batch);
					batch.Clear();
				}
			}
			if (totalScanned > 0)
			{
				Logger.PrintLog($"DatabaseUpsertStorageId: updated {totalUpdated} row(s), scanned {totalScanned} device(s).", ConsoleColor.Cyan);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("DatabaseUpsertStorageId error: " + ex.Message);
		}
	}

	private static int FlushStorageIdBatch(MySqlConnection connection, MySqlCommand command, MySqlParameter storageIdParam, MySqlParameter idParam, List<(DeviceInfo Device, long DeviceId, int StorageId)> batch)
	{
		int updatedRows = 0;
		MySqlTransaction myTrans = (command.Transaction = connection.BeginTransaction());
		try
		{
			foreach (var item2 in batch)
			{
				storageIdParam.Value = item2.StorageId;
				idParam.Value = item2.DeviceId;
				int affected = command.ExecuteNonQuery();
				updatedRows += affected;
				if (affected == 0)
				{
					Logger.PrintError($"DatabaseUpsertStorageId warning: no row updated for device_id={item2.DeviceId}, storage_id={item2.StorageId}");
				}
			}
			myTrans.Commit();
		}
		catch (Exception ex)
		{
			myTrans.Rollback();
			Logger.PrintError("DatabaseUpsertStorageId batch error: " + ex.Message);
			foreach (var item in batch)
			{
				lock (item.Device)
				{
					if (item.Device.is_changed_storageid == 0)
					{
						item.Device.is_changed_storageid = 1;
					}
				}
			}
		}
		finally
		{
			command.Transaction = null;
		}
		return updatedRows;
	}

	public static void LoadDeviceStateFromDB()
	{
		Stopwatch watch = Stopwatch.StartNew();
		try
		{
			var (newDevices, updatedDevices) = DataPool.SyncDeviceInfoWithDatabase();
			if (C08TransferService.IsEnabled && (newDevices.Count > 0 || updatedDevices.Count > 0))
			{
				C08TransferService.SafeFireAndForget(C08TransferService.SendVehicleBatchAsync(newDevices, updatedDevices));
			}
		}
		catch (Exception ex)
		{
			Logger.PrintLog("DataPool.SyncDeviceInfoWithDatabase error: " + ex.Message, ConsoleColor.Red);
		}
		watch.Stop();
		Logger.PrintLog("LoadDeviceStateFromDB done after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " (s)", ConsoleColor.Cyan);
	}

	public static void CheckAndUpdateDeviceState()
	{
		int lostGprsCount = 0;
		long utc_ts = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
		foreach (var (_, device) in DataPool.listDevices)
		{
			try
			{
				if (device.General.Status != Constants.DevStatus.LOST_GPRS && device.UpdateTimeUTC != 0L)
				{
					int timeOutGprs = device.Config.TimeoutGprs * 60;
					if (timeOutGprs < 1200)
					{
						timeOutGprs = 1200;
					}
					if (device.UpdateTimeUTC == 0L || utc_ts - device.UpdateTimeUTC > timeOutGprs)
					{
						lostGprsCount++;
						device.General.Status = Constants.DevStatus.LOST_GPRS;
						device.HistoryTransfering = 0;
						device.need_to_update = true;
						DeviceInfo updateDevice = device.Clone();
						if (device.DateTime > device.LastSaveZdataDataTime)
						{
							DataPool.PushDataToQueue(updateDevice);
							device.LastSaveZdataDataTime = device.DateTime;
						}
					}
				}
				if (device.HistoryTransfering == 1 && device.General.Status == Constants.DevStatus.LOST_GPRS)
				{
					device.HistoryTransfering = 0;
					device.need_to_update = true;
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError("CheckAndUpdateDeviceState error: " + ex.Message);
			}
		}
		if (lostGprsCount > 0)
		{
			Logger.PrintLog("CheckAndUpdateDeviceState done with " + lostGprsCount + " devices lost GPRS", ConsoleColor.Red);
		}
	}

	public static void UpdateDatabaseFrombackupFile()
	{
		DateTime now = DateTime.Now;
		if (string.IsNullOrEmpty(Program.DB_UPDATE_PATH) || !Directory.Exists(Program.DB_UPDATE_PATH))
		{
			return;
		}
		string logFilePath = Path.Combine(Program.DB_UPDATE_PATH, "lastest.log");
		MF.ExtractArchives(Program.DB_UPDATE_PATH);
		List<string> dirs = Directory.GetDirectories(Program.DB_UPDATE_PATH).ToList();
		if (dirs.Count == 0)
		{
			return;
		}
		dirs.Sort((string a, string b) => b.CompareTo(a));
		string latestDir = dirs.FirstOrDefault();
		if (string.IsNullOrEmpty(latestDir))
		{
			return;
		}
		string latestDirName = "";
		if (File.Exists(logFilePath))
		{
			latestDirName = File.ReadAllText(logFilePath);
		}
		if (latestDirName == latestDir)
		{
			return;
		}
		string[] files = Directory.GetFiles(latestDir);
		List<string> ignore_tables = new List<string> { "tbl_lastdata", "tbl_alertfuel", "tbl_alertfuel", "tbl_alerts", "tbl_device_send_ipport", "tbl_location_type", "tbl_norms" };
		for (int i = 0; i < files.Length; i++)
		{
			Stopwatch watch = Stopwatch.StartNew();
			string sqlfile = files[i];
			if (!sqlfile.EndsWith(".sql"))
			{
				continue;
			}
			string table_name = Path.GetFileNameWithoutExtension(sqlfile);
			if (ignore_tables.Contains(table_name))
			{
				continue;
			}
			string[] fileLines = File.ReadAllLines(sqlfile);
			List<string> fileContents = new List<string>();
			for (int k = 0; k < fileLines.Length / 10000 + 1; k++)
			{
				string fileContent = string.Join("\n", fileLines.Skip(k * 10000).Take(10000));
				fileContent = fileContent.Replace("'0000-00-00 00:00:00'", "'1970-01-01 00:00:00'");
				fileContents.Add(fileContent);
			}
			using MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			conn.Open();
			MySqlTransaction myTrans = conn.BeginTransaction();
			MySqlCommand command = new MySqlCommand();
			command.Connection = conn;
			command.Transaction = myTrans;
			command.CommandType = CommandType.Text;
			try
			{
				Logger.PrintLog("Prepare for update database table " + table_name, ConsoleColor.Green);
				command.CommandText = $"SET FOREIGN_KEY_CHECKS = 0; DROP TABLE IF EXISTS `{table_name}`; SET FOREIGN_KEY_CHECKS = 1;";
				command.ExecuteNonQuery();
				Logger.PrintLog("Dropped table " + table_name + " !", ConsoleColor.Green);
				for (int j = 0; j < fileContents.Count; j++)
				{
					string fileContent2 = fileContents[j];
					command.CommandText = fileContent2;
					command.ExecuteNonQuery();
					Logger.PrintLog("Excuted table `" + table_name + "` part " + (j + 1) + "/" + fileContents.Count, ConsoleColor.Green);
				}
				if (table_name == "tbl_devices")
				{
					try
					{
						command.CommandText = "ALTER TABLE `tbl_devices` ADD COLUMN `updated_at` DATETIME NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP();";
						command.ExecuteNonQuery();
					}
					catch
					{
					}
					command.CommandText = string.Format("UPDATE `tbl_devices` SET updated_at = '{0}' WHERE updated_at is null;", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
					command.ExecuteNonQuery();
				}
				myTrans.Commit();
				Logger.PrintLog("Update database from backup file " + sqlfile + " done after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " seconds!", ConsoleColor.Green);
				File.Delete(sqlfile);
				Console.WriteLine();
			}
			catch (Exception ex)
			{
				Logger.PrintError("Update database from backup file " + sqlfile + " error: " + ex.Message);
				Logger.WriteErrorLog("Update database from backup file " + sqlfile + " error: " + ex.ToString());
				myTrans.Rollback();
			}
			watch.Stop();
		}
		MysqlCommon.MigrateCreateTableDB();
		MysqlCommon.MigrateAlterTableDB();
		File.WriteAllText(logFilePath, latestDir);
	}

	public static void PrintScheduleLog()
	{
		Logger.PrintPackageCounter();
		Logger.PrintRecalculateDistanceCounter();
		Logger.PrintApiProcessorTimeStats();
	}

	public static void GetTCTTrackingData()
	{
		try
		{
			List<TCTDeviceTracking> packages = TCTConnect.GetTrackingInfo();
			for (int i = 0; i < packages.Count; i++)
			{
				TCTProcessor.ProcessPackage(packages[i]);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("TCTConnect error: " + ex.Message);
		}
	}

	public static void GetTrackingvnData()
	{
		List<string> trackNames = (from d in DataPool.listDevices.Values
			where d.DevType == "103"
			select d.IMEI).Distinct().ToList();
		if (trackNames.Count == 0)
		{
			return;
		}
		try
		{
			List<TrackingvnPackage> packages = TrackingvnConnect.GetTrackDetail(trackNames);
			for (int i = 0; i < packages.Count; i++)
			{
				TrackingvnProcessor.ProcessPackage(packages[i]);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("GetTrackingvnData error: " + ex.Message);
		}
	}

	public static void DeleteOutdateCollections()
	{
		try
		{
			MongoDbCommon.DeleteDataCollectionLessThanDate(DateTime.UtcNow.AddHours(7.0).Date.AddMonths(-3));
		}
		catch (Exception ex)
		{
			Logger.PrintError("DeleteOutdateCollections error: " + ex.Message);
		}
	}

	public static void ProcessAithingsHistoryPool()
	{
		List<string> imeis = AithingsHistoryPool.GetImeisReadyToProcess();
		if (imeis.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < imeis.Count; k++)
		{
			string imei = imeis[k];
			AithingsHistoryPool.SetProcessing(imei, value: true);
			try
			{
				List<AithingsPackage> packets = AithingsHistoryPool.TakePackets(imei);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((AithingsPackage a, AithingsPackage b) => string.Compare(a.timestamp, b.timestamp, StringComparison.Ordinal));
				if (!DataPool.deviceImeiMaps.TryGetValue(imei, out var device_id))
				{
					Logger.PrintLog($"ProcessAithingsHistoryPool: IMEI {imei} not found in deviceImeiMaps, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessAithingsHistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp;
				DateTime maxTimestamp;
				try
				{
					minTimestamp = DateTime.ParseExact(packets.First().timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
					maxTimestamp = DateTime.ParseExact(packets.Last().timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
				}
				catch (Exception ex3)
				{
					Logger.PrintError("ProcessAithingsHistoryPool: failed to parse timestamp range for IMEI " + imei + ": " + ex3.Message);
					goto end_IL_0027;
				}
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessAithingsHistoryPool: processing {packets.Count} packets for IMEI {imei} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "AITHINGS");
				foreach (AithingsPackage pkg in packets)
				{
					try
					{
						DateTime pkgTimestamp;
						try
						{
							pkgTimestamp = DateTime.ParseExact(pkg.timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
						}
						catch
						{
							Logger.PrintError($"ProcessAithingsHistoryPool: invalid timestamp '{pkg.timestamp}' for IMEI {imei}, skipping packet");
							goto end_IL_02bc;
						}
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= pkgTimestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						AithingsProcessor.ProcessHistoryPackage(pkg, shadowDevice, liveDevice);
						end_IL_02bc:;
					}
					catch (Exception ex2)
					{
						Logger.PrintError("ProcessAithingsHistoryPool: packet error for IMEI " + imei + ": " + ex2.Message);
					}
				}
				end_IL_0027:;
			}
			catch (Exception ex)
			{
				Logger.PrintError("ProcessAithingsHistoryPool: error for IMEI " + imei + ": " + ex.Message);
			}
			finally
			{
				AithingsHistoryPool.SetProcessing(imei, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("AITHINGS", processedThisRun);
	}

	public static void ProcessSmboxHistoryPool()
	{
		List<string> imeis = SmboxHistoryPool.GetImeisReadyToProcess();
		if (imeis.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < imeis.Count; k++)
		{
			string imei = imeis[k];
			SmboxHistoryPool.SetProcessing(imei, value: true);
			try
			{
				List<AithingsPackage> packets = SmboxHistoryPool.TakePackets(imei);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((AithingsPackage a, AithingsPackage b) => string.Compare(a.timestamp, b.timestamp, StringComparison.Ordinal));
				if (!DataPool.deviceImeiMaps.TryGetValue(imei, out var device_id))
				{
					Logger.PrintLog($"ProcessSmboxHistoryPool: IMEI {imei} not found in deviceImeiMaps, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessSmboxHistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp;
				DateTime maxTimestamp;
				try
				{
					minTimestamp = DateTime.ParseExact(packets.First().timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
					maxTimestamp = DateTime.ParseExact(packets.Last().timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
				}
				catch (Exception ex3)
				{
					Logger.PrintError("ProcessSmboxHistoryPool: failed to parse timestamp range for IMEI " + imei + ": " + ex3.Message);
					goto end_IL_0027;
				}
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessSmboxHistoryPool: processing {packets.Count} packets for IMEI {imei} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "SMBOX");
				foreach (AithingsPackage pkg in packets)
				{
					try
					{
						DateTime pkgTimestamp;
						try
						{
							pkgTimestamp = DateTime.ParseExact(pkg.timestamp, "yyyyMMddHHmmss", CultureInfo.InvariantCulture);
						}
						catch
						{
							Logger.PrintError($"ProcessSmboxHistoryPool: invalid timestamp '{pkg.timestamp}' for IMEI {imei}, skipping packet");
							goto end_IL_02bc;
						}
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= pkgTimestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						SmboxProcessor.ProcessHistoryPackage(pkg, shadowDevice, liveDevice);
						end_IL_02bc:;
					}
					catch (Exception ex2)
					{
						Logger.PrintError("ProcessSmboxHistoryPool: packet error for IMEI " + imei + ": " + ex2.Message);
					}
				}
				end_IL_0027:;
			}
			catch (Exception ex)
			{
				Logger.PrintError("ProcessSmboxHistoryPool: error for IMEI " + imei + ": " + ex.Message);
			}
			finally
			{
				SmboxHistoryPool.SetProcessing(imei, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("SMBOX", processedThisRun);
	}

	public static void ProcessKafkaHistoryPool()
	{
		List<long> deviceIds = KafkaHistoryPool.GetDeviceIdsReadyToProcess();
		if (deviceIds.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < deviceIds.Count; k++)
		{
			long device_id = deviceIds[k];
			KafkaHistoryPool.SetProcessing(device_id, value: true);
			try
			{
				List<KafkaHistoryItem> packets = KafkaHistoryPool.TakePackets(device_id);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((KafkaHistoryItem a, KafkaHistoryItem b) => a.Timestamp.CompareTo(b.Timestamp));
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessKafkaHistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp = packets.First().Timestamp;
				DateTime maxTimestamp = packets.Last().Timestamp;
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessKafkaHistoryPool: processing {packets.Count} packets for device_id {device_id} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "KAFKA");
				foreach (KafkaHistoryItem item in packets)
				{
					try
					{
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= item.Timestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						KafkaProcessor.ProcessHistoryItem(item, shadowDevice);
					}
					catch (Exception ex2)
					{
						Logger.PrintError($"ProcessKafkaHistoryPool: packet error for device_id {device_id}: " + ex2.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"ProcessKafkaHistoryPool: error for device_id {device_id}: " + ex.Message);
			}
			finally
			{
				KafkaHistoryPool.SetProcessing(device_id, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("KAFKA", processedThisRun);
	}

	public static void ProcessEV04HistoryPool()
	{
		List<long> deviceIds = EV04HistoryPool.GetDeviceIdsReadyToProcess();
		if (deviceIds.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < deviceIds.Count; k++)
		{
			long device_id = deviceIds[k];
			EV04HistoryPool.SetProcessing(device_id, value: true);
			try
			{
				List<EV04HistoryItem> packets = EV04HistoryPool.TakePackets(device_id);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((EV04HistoryItem a, EV04HistoryItem b) => a.Timestamp.CompareTo(b.Timestamp));
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessEV04HistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp = packets.First().Timestamp;
				DateTime maxTimestamp = packets.Last().Timestamp;
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessEV04HistoryPool: processing {packets.Count} packets for device_id {device_id} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "EV04");
				foreach (EV04HistoryItem item in packets)
				{
					try
					{
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= item.Timestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						EV04MessageProcessor.ProcessHistoryMessage(item, shadowDevice);
					}
					catch (Exception ex2)
					{
						Logger.PrintError($"ProcessEV04HistoryPool: packet error for device_id {device_id}: " + ex2.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"ProcessEV04HistoryPool: error for device_id {device_id}: " + ex.Message);
			}
			finally
			{
				EV04HistoryPool.SetProcessing(device_id, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("EV04", processedThisRun);
	}

	public static void ProcessProtrackHistoryPool()
	{
		List<long> deviceIds = ProtrackHistoryPool.GetDeviceIdsReadyToProcess();
		if (deviceIds.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < deviceIds.Count; k++)
		{
			long device_id = deviceIds[k];
			ProtrackHistoryPool.SetProcessing(device_id, value: true);
			try
			{
				List<ProtrackHistoryItem> packets = ProtrackHistoryPool.TakePackets(device_id);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((ProtrackHistoryItem a, ProtrackHistoryItem b) => a.Timestamp.CompareTo(b.Timestamp));
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessProtrackHistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp = packets.First().Timestamp;
				DateTime maxTimestamp = packets.Last().Timestamp;
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessProtrackHistoryPool: processing {packets.Count} packets for device_id {device_id} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "PROTRACK_TCP");
				foreach (ProtrackHistoryItem item in packets)
				{
					try
					{
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= item.Timestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						ProtrackMessageProcessor.ProcessHistoryMessage(item, shadowDevice);
					}
					catch (Exception ex2)
					{
						Logger.PrintError($"ProcessProtrackHistoryPool: packet error for device_id {device_id}: " + ex2.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"ProcessProtrackHistoryPool: error for device_id {device_id}: " + ex.Message);
			}
			finally
			{
				ProtrackHistoryPool.SetProcessing(device_id, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("PROTRACK", processedThisRun);
	}

	public static void ProcessTCTHistoryPool()
	{
		List<long> deviceIds = TCTHistoryPool.GetDeviceIdsReadyToProcess();
		if (deviceIds.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < deviceIds.Count; k++)
		{
			long device_id = deviceIds[k];
			TCTHistoryPool.SetProcessing(device_id, value: true);
			try
			{
				List<TCTDeviceTracking> packets = TCTHistoryPool.TakePackets(device_id);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((TCTDeviceTracking a, TCTDeviceTracking b) => a.LocalTime.CompareTo(b.LocalTime));
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessTCTHistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp = packets.First().LocalTime;
				DateTime maxTimestamp = packets.Last().LocalTime;
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessTCTHistoryPool: processing {packets.Count} packets for device_id {device_id} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "TCT");
				foreach (TCTDeviceTracking pkg in packets)
				{
					try
					{
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= pkg.LocalTime)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						TCTProcessor.ProcessHistoryPackage(pkg, shadowDevice, liveDevice);
					}
					catch (Exception ex2)
					{
						Logger.PrintError($"ProcessTCTHistoryPool: packet error for device_id {device_id}: " + ex2.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"ProcessTCTHistoryPool: error for device_id {device_id}: " + ex.Message);
			}
			finally
			{
				TCTHistoryPool.SetProcessing(device_id, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("TCT", processedThisRun);
	}

	public static void ProcessTrackingvnHistoryPool()
	{
		List<long> deviceIds = TrackingvnHistoryPool.GetDeviceIdsReadyToProcess();
		if (deviceIds.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < deviceIds.Count; k++)
		{
			long device_id = deviceIds[k];
			TrackingvnHistoryPool.SetProcessing(device_id, value: true);
			try
			{
				List<TrackingvnPackage> packets = TrackingvnHistoryPool.TakePackets(device_id);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((TrackingvnPackage a, TrackingvnPackage b) => a.TakeGmt7Datetime().CompareTo(b.TakeGmt7Datetime()));
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessTrackingvnHistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp = packets.First().TakeGmt7Datetime();
				DateTime maxTimestamp = packets.Last().TakeGmt7Datetime();
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessTrackingvnHistoryPool: processing {packets.Count} packets for device_id {device_id} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "TRACKINGVN");
				foreach (TrackingvnPackage pkg in packets)
				{
					try
					{
						DateTime pkgTimestamp = pkg.TakeGmt7Datetime();
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= pkgTimestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						TrackingvnProcessor.ProcessHistoryPackage(pkg, shadowDevice, liveDevice);
					}
					catch (Exception ex2)
					{
						Logger.PrintError($"ProcessTrackingvnHistoryPool: packet error for device_id {device_id}: " + ex2.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"ProcessTrackingvnHistoryPool: error for device_id {device_id}: " + ex.Message);
			}
			finally
			{
				TrackingvnHistoryPool.SetProcessing(device_id, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("TRACKINGVN", processedThisRun);
	}

	public static void ProcessWetrackHistoryPool()
	{
		List<long> deviceIds = WetrackHistoryPool.GetDeviceIdsReadyToProcess();
		if (deviceIds.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < deviceIds.Count; k++)
		{
			long device_id = deviceIds[k];
			WetrackHistoryPool.SetProcessing(device_id, value: true);
			try
			{
				List<WetrackHistoryItem> packets = WetrackHistoryPool.TakePackets(device_id);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((WetrackHistoryItem a, WetrackHistoryItem b) => a.Timestamp.CompareTo(b.Timestamp));
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessWetrackHistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp = packets.First().Timestamp;
				DateTime maxTimestamp = packets.Last().Timestamp;
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessWetrackHistoryPool: processing {packets.Count} packets for device_id {device_id} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "WETRACK");
				foreach (WetrackHistoryItem item in packets)
				{
					try
					{
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= item.Timestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						WetrackProcessor.ProcessHistoryMessage(item, shadowDevice, liveDevice);
					}
					catch (Exception ex2)
					{
						Logger.PrintError($"ProcessWetrackHistoryPool: packet error for device_id {device_id}: " + ex2.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"ProcessWetrackHistoryPool: error for device_id {device_id}: " + ex.Message);
			}
			finally
			{
				WetrackHistoryPool.SetProcessing(device_id, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("WETRACK", processedThisRun);
	}

	public static void ProcessRabbitHistoryPool()
	{
		List<long> deviceIds = RabbitHistoryPool.GetDeviceIdsReadyToProcess();
		if (deviceIds.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < deviceIds.Count; k++)
		{
			long device_id = deviceIds[k];
			RabbitHistoryPool.SetProcessing(device_id, value: true);
			try
			{
				List<RabbitHistoryItem> packets = RabbitHistoryPool.TakePackets(device_id);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((RabbitHistoryItem a, RabbitHistoryItem b) => a.Timestamp.CompareTo(b.Timestamp));
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessRabbitHistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp = packets.First().Timestamp;
				DateTime maxTimestamp = packets.Last().Timestamp;
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessRabbitHistoryPool: processing {packets.Count} packets for device_id {device_id} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, "RABBIT_TCP");
				foreach (RabbitHistoryItem item in packets)
				{
					try
					{
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= item.Timestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						RabbitProcessor.ProcessHistoryItem(item, shadowDevice, liveDevice);
					}
					catch (Exception ex2)
					{
						Logger.PrintError($"ProcessRabbitHistoryPool: packet error for device_id {device_id}: " + ex2.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"ProcessRabbitHistoryPool: error for device_id {device_id}: " + ex.Message);
			}
			finally
			{
				RabbitHistoryPool.SetProcessing(device_id, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("RABBIT", processedThisRun);
	}

	public static void ProcessTG102HistoryPool()
	{
		List<long> deviceIds = TG102HistoryPool.GetDeviceIdsReadyToProcess();
		if (deviceIds.Count == 0)
		{
			return;
		}
		int processedThisRun = 0;
		for (int k = 0; k < deviceIds.Count; k++)
		{
			long device_id = deviceIds[k];
			TG102HistoryPool.SetProcessing(device_id, value: true);
			try
			{
				List<TG102HistoryItem> packets = TG102HistoryPool.TakePackets(device_id);
				if (packets.Count == 0)
				{
					continue;
				}
				processedThisRun += packets.Count;
				packets.Sort((TG102HistoryItem a, TG102HistoryItem b) => a.Timestamp.CompareTo(b.Timestamp));
				if (!DataPool.listDevices.TryGetValue(device_id, out DeviceInfo liveDevice))
				{
					Logger.PrintLog($"ProcessTG102HistoryPool: device_id {device_id} not found in listDevices, skipping {packets.Count} packets", ConsoleColor.Red);
					continue;
				}
				DateTime minTimestamp = packets.First().Timestamp;
				DateTime maxTimestamp = packets.Last().Timestamp;
				List<ZData> zdatas = MongoDbCommon.GetZdataByDeviceIdAndTimeRange(device_id, minTimestamp.AddMinutes(-20.0), maxTimestamp);
				Logger.PrintLog($"ProcessTG102HistoryPool: processing {packets.Count} packets for device_id {device_id} [{minTimestamp:yyyy-MM-dd HH:mm:ss} → {maxTimestamp:yyyy-MM-dd HH:mm:ss}], {zdatas.Count} ZData points loaded", ConsoleColor.Yellow);
				ZData initialZdata = null;
				for (int j = zdatas.Count - 1; j >= 0; j--)
				{
					if (zdatas[j].timestamp <= minTimestamp)
					{
						initialZdata = zdatas[j];
						break;
					}
				}
				DeviceInfo shadowDevice = CreateHistoryShadowDevice(liveDevice, initialZdata, packets.First().ProcessorType);
				foreach (TG102HistoryItem item in packets)
				{
					try
					{
						ZData closestZdata = null;
						for (int i = zdatas.Count - 1; i >= 0; i--)
						{
							if (zdatas[i].timestamp <= item.Timestamp)
							{
								closestZdata = zdatas[i];
								break;
							}
						}
						if (closestZdata != null && closestZdata.timestamp > shadowDevice.DateTime)
						{
							shadowDevice.ApplyStateFromZdata(closestZdata);
						}
						TG102TCPProcessor.ProcessHistoryItem(item, shadowDevice, liveDevice);
					}
					catch (Exception ex2)
					{
						Logger.PrintError($"ProcessTG102HistoryPool: packet error for device_id {device_id}: " + ex2.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"ProcessTG102HistoryPool: error for device_id {device_id}: " + ex.Message);
			}
			finally
			{
				TG102HistoryPool.SetProcessing(device_id, value: false);
			}
		}
		HistoryPoolProcessingStats.Record("TG102", processedThisRun);
	}

	private static DeviceInfo CreateHistoryShadowDevice(DeviceInfo liveDevice, ZData? closestZdata, string processorModel)
	{
		DeviceInfo shadow = new DeviceInfo
		{
			Id = liveDevice.Id,
			IMEI = liveDevice.IMEI,
			NumberPlate = liveDevice.NumberPlate,
			NumberPlateProcessed = liveDevice.NumberPlateProcessed,
			Name = liveDevice.Name,
			DevType = liveDevice.DevType,
			DevTypeName = liveDevice.DevTypeName,
			CarTypeName = liveDevice.CarTypeName,
			Protocol = liveDevice.Protocol,
			Model = liveDevice.Model,
			Active = liveDevice.Active,
			IsLog = liveDevice.IsLog,
			StorageId = liveDevice.StorageId,
			processor_model = processorModel,
			Config = liveDevice.Config,
			TransportType = liveDevice.TransportType,
			User = liveDevice.User,
			DefaultDriverCode = liveDevice.DefaultDriverCode,
			DefaultDriverName = liveDevice.DefaultDriverName
		};
		if (closestZdata != null)
		{
			shadow.ApplyStateFromZdata(closestZdata);
		}
		else
		{
			shadow.GPS = JsonConvert.DeserializeObject<GPSModel>(JsonConvert.SerializeObject(liveDevice.GPS)) ?? new GPSModel();
			shadow.General = JsonConvert.DeserializeObject<GeneralModel>(JsonConvert.SerializeObject(liveDevice.General)) ?? new GeneralModel();
			shadow.Measurement = liveDevice.Measurement.Clone();
			shadow.Driver = liveDevice.Driver.Clone();
			shadow.LastData = JsonConvert.DeserializeObject<LastDataModel>(JsonConvert.SerializeObject(liveDevice.LastData)) ?? new LastDataModel();
			shadow.DateTime = liveDevice.DateTime;
			shadow.TimestampUTC = liveDevice.TimestampUTC;
			shadow.DateTimeValue = liveDevice.DateTimeValue;
			shadow.Date = liveDevice.Date;
			shadow.Time = liveDevice.Time;
			shadow.LastTimeCalculateGPS = liveDevice.LastTimeCalculateGPS;
		}
		return shadow;
	}
}
