using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MongoDB.Driver;
using VNET_REPORT_APIS.Dao;
using VNET_REPORT_APIS.Models;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.ReportModel;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Dataflows;

public class JobSchedule
{
	public static Dictionary<string, Task> taskList = new Dictionary<string, Task> { 
	{
		"calculate-reports",
		new Task(CalculateReports)
	} };

	// Ngày (giờ VN) đã chạy calculate-reports gần nhất, để mỗi ngày chỉ chạy một lần.
	private static DateTime lastCalculateReportsDate = DateTime.MinValue;

	public static void RunTask(string taskname)
	{
		DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
		// Chạy 1 lần/ngày lúc 03:00 giờ VN (timer gọi mỗi giây nên cần chặn chạy lặp trong phút 03:00).
		if (taskname == "calculate-reports" && gmt7Now.Hour == 3 && gmt7Now.Minute == 0 && lastCalculateReportsDate != gmt7Now.Date)
		{
			lastCalculateReportsDate = gmt7Now.Date;
			taskList[taskname] = Task.Run((Action)CalculateReports);
		}
	}

	public static void CalculateReports()
	{
		// Tính báo cáo cho ngày hôm qua: [hôm qua 00:00, hôm nay 00:00)
		DateTime toDate = DateTime.UtcNow.AddHours(7.0).Date;
		string toDateString = toDate.ToString("yyyy-MM-dd HH:mm:ss");
		string fromDateString = toDate.AddDays(-1.0).ToString("yyyy-MM-dd HH:mm:ss");
		CalculateReportsFromTo(fromDateString, toDateString);
	}

	public static void CalculateReportsFromTo(string from_date, string to_date)
	{
		DateTime fromDate = DateTime.ParseExact(from_date, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
		DateTime toDate = DateTime.ParseExact(to_date, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
		try
		{
			IMongoCollection<BC01DataModel> bc01_collection = Program.mongoDb.GetCollection<BC01DataModel>("tbl_bc01_date_reports", (MongoCollectionSettings)null);
			Dictionary<long, Dictionary<DateTime, BC01DataModel>> bc01_avaiable_reports = BC01DataModel.GetFromTo(fromDate, toDate);
			IMongoCollection<BC03DataModel> bc03_collection = Program.mongoDb.GetCollection<BC03DataModel>("tbl_bc03_date_reports", (MongoCollectionSettings)null);
			Dictionary<long, Dictionary<DateTime, BC03DataModel>> bc03_avaiable_reports = BC03DataModel.GetFromTo(fromDate, toDate);
			IMongoCollection<BC25DataModel> bc25_collection = Program.mongoDb.GetCollection<BC25DataModel>("tbl_bc25_date_reports", (MongoCollectionSettings)null);
			Dictionary<long, Dictionary<string, List<BC25DataModel>>> bc25_avaiable_reports = BC25DataModel.GetFromTo(fromDate, toDate);
			IMongoCollection<BC26DataModel> bc26_collection = Program.mongoDb.GetCollection<BC26DataModel>("tbl_bc26_date_reports", (MongoCollectionSettings)null);
			Dictionary<long, Dictionary<DateTime, BC26DataModel>> bc26_avaiable_reports = BC26DataModel.GetFromTo(fromDate, toDate);
			string trktime = fromDate.AddDays(-1.0).ToString("yyyy-MM-dd HH:mm:ss");
			List<DeviceInfo> devices = MysqlCommon.GetListDeviceByTrktime(trktime);
			List<VitriotoLocation> all_locations = VitriotoLocation.GetAll();
			for (int i = 0; i < devices.Count; i++)
			{
				int report_cnt = 0;
				DeviceInfo device = devices[i];
				List<VitriotoLocation> locations = all_locations.Where((VitriotoLocation l) => l.username == device.User.UserName).ToList();
				List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
				DateTime dt = fromDate;
				while (dt < toDate)
				{
					DateTime date = dt.Date;
					string datestr = date.ToString("yyyy-MM-dd");
					List<ZData> zdatas = new List<ZData>();
					if (!bc01_avaiable_reports.ContainsKey(device.Id) || !bc01_avaiable_reports[device.Id].ContainsKey(date))
					{
						zdatas = MongoCommon.GetZDataByDate(device.Id, date);
						if (zdatas.Count > 0)
						{
							BC01DataModel report5 = new BC01DataModel(device, zdatas, locations);
							if (report5.getValid())
							{
								try
								{
									bc01_collection.InsertOne(report5, (InsertOneOptions)null, default(CancellationToken));
									Program.PrintLog($"Inserted BC01 report for device {device.Id} for date {date:yyyy-MM-dd}", ConsoleColor.Green);
									report_cnt++;
								}
								catch (Exception ex6)
								{
									Program.PrintLog($"Error inserting BC01 report for device {device.Id} for date {date:yyyy-MM-dd}: {ex6.Message}", ConsoleColor.Red);
								}
							}
						}
					}
					if (!bc03_avaiable_reports.ContainsKey(device.Id) || !bc03_avaiable_reports[device.Id].ContainsKey(date))
					{
						if (zdatas.Count == 0)
						{
							zdatas = MongoCommon.GetZDataByDate(device.Id, date);
						}
						if (zdatas.Count > 0)
						{
							List<FuelChangeData> fuelChanges = new List<FuelChangeData>();
							if (sensors.Count > 0)
							{
								List<ZData> listZdata2 = FuelUtils.ProcessNullValueFuel(zdatas, sensors[0], date, date.AddDays(1.0));
								fuelChanges = FuelUtils.ProcessFuelChangeData(listZdata2, sensors[0], locations);
							}
							BC03DataModel report4 = new BC03DataModel(device, zdatas, fuelChanges, sensors);
							if (report4.getValid())
							{
								try
								{
									bc03_collection.InsertOne(report4, (InsertOneOptions)null, default(CancellationToken));
									Program.PrintLog($"Inserted BC03 report for device {device.Id} for date {date:yyyy-MM-dd}", ConsoleColor.Green);
									report_cnt++;
								}
								catch (Exception ex5)
								{
									Program.PrintLog($"Error inserting BC03 report for device {device.Id} for date {date:yyyy-MM-dd}: {ex5.Message}", ConsoleColor.Red);
								}
							}
						}
					}
					if (!bc25_avaiable_reports.ContainsKey(device.Id) || !bc25_avaiable_reports[device.Id].ContainsKey(datestr))
					{
						if (zdatas.Count == 0)
						{
							zdatas = MongoCommon.GetZDataByDate(device.Id, date);
						}
						if (zdatas.Count > 0 && sensors.Count > 0)
						{
							int no = 0;
							foreach (Sensor sensor in sensors)
							{
								no++;
								List<ZData> listZdata = FuelUtils.ProcessNullValueFuel(zdatas, sensor, date, date.AddDays(1.0).AddHours(2.0));
								List<FuelChangeData> fuelChangeDatas = FuelUtils.ProcessFuelChangeData(listZdata, sensor, locations);
								foreach (FuelChangeData fuelChangeData in fuelChangeDatas)
								{
									BC25DataModel report3 = new BC25DataModel(fuelChangeData, sensor, no, device);
									if (report3.getValid())
									{
										try
										{
											bc25_collection.InsertOne(report3, (InsertOneOptions)null, default(CancellationToken));
										}
										catch (Exception ex4)
										{
											Program.WriteError("Insert BC25 report to MongoDB error: " + ex4.Message);
										}
									}
								}
							}
						}
						else
						{
							BC25DataModel report2 = new BC25DataModel(device.Id, date.AddHours(12.0));
							try
							{
								bc25_collection.InsertOne(report2, (InsertOneOptions)null, default(CancellationToken));
							}
							catch (Exception ex3)
							{
								Program.WriteError("Insert default BC25 report to MongoDB error: " + ex3.Message);
							}
						}
					}
					if (!bc26_avaiable_reports.ContainsKey(device.Id) || !bc26_avaiable_reports[device.Id].ContainsKey(date))
					{
						if (zdatas.Count == 0)
						{
							zdatas = MongoCommon.GetZDataByDate(device.Id, date);
						}
						if (zdatas.Count > 0 && sensors.Count > 0)
						{
							BC26DataModel report = new BC26DataModel(datestr, zdatas, sensors, i + 1, device, date, date.AddDays(1.0), locations);
							if (report.getValid())
							{
								try
								{
									bc26_collection.InsertOne(report, (InsertOneOptions)null, default(CancellationToken));
									Program.PrintLog($"Inserted BC26 report for device {device.Id} for date {date:yyyy-MM-dd}", ConsoleColor.Green);
									report_cnt++;
								}
								catch (Exception ex2)
								{
									Program.PrintLog($"Error inserting BC26 report for device {device.Id} for date {date:yyyy-MM-dd}: {ex2.Message}", ConsoleColor.Red);
								}
							}
						}
					}
					dt = dt.AddDays(1.0);
				}
				Program.PrintLog($"Inserted {report_cnt} records, progress CalculateReports: {i + 1}/{devices.Count} devices processed.", ConsoleColor.Yellow);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Error in Job CalculateReports: " + ex.Message);
		}
	}
}
