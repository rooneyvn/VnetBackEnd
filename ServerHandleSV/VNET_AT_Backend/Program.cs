using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using MongoDB.Driver;
using MySqlConnector;
using Npgsql;
using VNET_AT_Backend.Connectors;
using VNET_AT_Backend.DAO;
using VNET_AT_Backend.Handlers;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.Common;
using VNET_AT_Backend.Models.DeviceData;
using VNET_AT_Backend.Processors.Common;
using VNET_AT_Backend.Processors.Concox7878.EV04;
using VNET_AT_Backend.Processors.Concox7878.Protrack;
using VNET_AT_Backend.Processors.VNETGPS.TG102;
using VNET_AT_Backend.TransferModule.C08;
using VNET_AT_Backend.Ultils;
using VNET_AT_Backend.Ultils.Helpers;

namespace VNET_AT_Backend;

public class Program
{
	private static Timer aTimer;

	public static int timezone = 7;

	public static readonly DateTime AppStartTimeUtc = DateTime.UtcNow;

	private static TimeSpan onlineTime;

	public static DateTime lastDbWriteError = DateTime.Now;

	public static bool mqtt_disable = true;

	public static int log_level = 0;

	public static TG102ServerHandler handler { get; set; } = null;


	public static EV04ServerHandler ev04_handler { get; set; } = null;


	public static ProtrackServerHandler protrack_handler { get; set; } = null;


	public static TCPServerHandler common_handler { get; set; } = null;


	public static IMongoDatabase mongoDb { get; set; }

	public static IMongoCollection<ZDriver> mongoZDriverCollection { get; set; } = null;


	public static IMongoCollection<DriverViolation> mongoDriverViolationsCollection { get; set; } = null;


	public static string HOST { get; set; } = "0.0.0.0";


	public static int API_PORT { get; set; } = 10000;


	public static int TCP_PORT { get; set; } = 13579;


	public static int TCP_TG102_PORT { get; set; } = 13579;


	public static int TCP_EV04_PORT { get; set; } = 13580;


	public static int TCP_C05_PORT { get; set; } = 13581;


	public static int TCP_PROTRACK_PORT { get; set; } = 13582;


	public static int TCP_COMMON_PORT { get; set; } = 12345;


	public static bool TCP_IDLE_CLEANUP_ENABLED { get; set; } = true;


	public static int TCP_IDLE_TIMEOUT_SECONDS { get; set; } = 3600;


	public static string MYSQL_CONNECTION_STRING { get; set; } = string.Empty;


	public static string POSTGIS_CONNECTION_STRING { get; set; } = string.Empty;


	public static string MONGODB_CONNECTION_STRING { get; set; } = string.Empty;


	public static string TOPGPS_CONNECTION_STRING { get; set; } = string.Empty;


	public static string DB_UPDATE_PATH { get; set; } = string.Empty;


	public static string GOOGLE_GEO_API_KEY { get; set; } = string.Empty;


	public static HandleMQTT mqtt { get; set; }

	public static void Main(string[] args)
	{
		try
		{
			DeviceInfo device = new DeviceInfo();
			string gps_hexstring = "24249600200019012610505923040707070707070707050505080907070505050506060D0D0A0A0A04040404C300675E2323";
			byte[] data = MF.HexStringToByteArray(gps_hexstring);
			byte[] type = data.Skip(2).Take(2).Reverse()
				.ToArray();
			Constants.TCPPackageType dataType = (Constants.TCPPackageType)BitConverter.ToUInt16(type);
			TCPGPSPackage gps = new TCPGPSPackage(data);
			device.ApplyTCPGPSPackage(data);
			string speed_hexstring = "24249600200019012610492900000000000000000C0B0A0A0707040403030404020204040000000000000000C00029572323";
			data = MF.HexStringToByteArray(speed_hexstring);
			type = data.Skip(2).Take(2).Reverse()
				.ToArray();
			dataType = (Constants.TCPPackageType)BitConverter.ToUInt16(type);
			TCPSpeedPackage speed = new TCPSpeedPackage(data);
			device.ApplyTCPSpeedPackage(data);
			string general_hexstring = "242434000C00190126132840006D000000000000000F5F063D005D322323";
			data = MF.HexStringToByteArray(general_hexstring);
			device.ApplyTCPGeneralPackage(data);
			string driver_hexstring = "242497000E001706261013590264A88E1D530104E0000000270015004BF92323";
			byte[] driver_as_byte = MF.HexStringToByteArray(driver_hexstring);
			TCPDriverPackage driver = new TCPDriverPackage(driver_as_byte);
			device.ApplyTCPDriverPackage(driver_as_byte);
			string ev04_94_hexstring = "787824311A0612020530CF01B84D2D0B9C54790014000000000000000000000001000000083D120D0A";
			EV04MessageProcessor.ParseLocationExtraPackage(ev04_94_hexstring, ref device);
		}
		catch (Exception ex)
		{
			Logger.PrintError(ex.ToString());
		}
		Directory.CreateDirectory("logs");
		Directory.CreateDirectory("handle-logs");
		Directory.CreateDirectory("error_packages");
		Directory.CreateDirectory("device-packages");
		Directory.CreateDirectory("device-logs");
		AppDomain.CurrentDomain.ProcessExit += delegate
		{
			Logger.FlushAndCloseAllWriters();
		};
		ReadConfig();
		if (!CheckAllConnection())
		{
			Environment.Exit(0);
		}
		mongoZDriverCollection = MongoDbCommon.CreateTimeSeriesZdriverCollectionIfNotExists();
		mongoDriverViolationsCollection = MongoDbCommon.CreateTimeSeriesDriverViolationsCollectionIfNotExists();
		MysqlCommon.MigrateCreateTableDB();
		MysqlCommon.MigrateAlterTableDB();
		MysqlCommon.UpsertDriverFromLastData();
		DataPool.LoadDeviceFromDB();
		DataPool.LoadDriverLogoutFromDB();
		DriverRfidCache.LoadFromDB();
		JobSchedule.Init();
		StartTCPServer();
		if (!mqtt_disable)
		{
			mqtt = new HandleMQTT();
		}
		CreateTimer();
		CreateApiHostBuilder(args).Build().Run();
	}

	private static void StartTCPServer()
	{
		try
		{
			handler = new TG102ServerHandler(TCP_TG102_PORT);
		}
		catch (Exception e4)
		{
			Logger.exLog(null, e4.ToString());
			Logger.exLog(null, "INIT NETWORK FAILED");
		}
		try
		{
			ev04_handler = new EV04ServerHandler(TCP_EV04_PORT);
		}
		catch (Exception e3)
		{
			Logger.exLog(null, e3.ToString());
			Logger.exLog(null, "INIT NETWORK FAILED");
		}
		try
		{
			protrack_handler = new ProtrackServerHandler(TCP_PROTRACK_PORT);
		}
		catch (Exception e2)
		{
			Logger.exLog(null, e2.ToString());
			Logger.exLog(null, "INIT PROTRACK NETWORK FAILED");
		}
		try
		{
			common_handler = new TCPServerHandler(TCP_COMMON_PORT);
		}
		catch (Exception e)
		{
			Logger.exLog(null, e.ToString());
			Logger.exLog(null, "INIT COMMON TCP NETWORK FAILED");
		}
	}

	private static void CreateTimer()
	{
		aTimer = new Timer();
		aTimer.Interval = 1000.0;
		aTimer.Elapsed += TimerAction;
		aTimer.AutoReset = true;
		aTimer.Enabled = true;
	}

	private static void TimerAction(object source, ElapsedEventArgs e)
	{
		foreach (string taskname in JobSchedule.taskList.Keys)
		{
			if (JobSchedule.taskList[taskname].Status != TaskStatus.Running)
			{
				JobSchedule.RunTask(taskname);
			}
		}
	}

	private static IHostBuilder CreateApiHostBuilder(string[] args)
	{
		return Host.CreateDefaultBuilder(args).ConfigureWebHostDefaults(delegate(IWebHostBuilder webBuilder)
		{
			webBuilder.UseStartup<Startup>().UseUrls("http://" + HOST + ":" + API_PORT + "/");
		});
	}

	public static void ReadConfig()
	{
		try
		{
			string[] s = File.ReadAllLines("config.txt");
			Dictionary<string, string> parameters = new Dictionary<string, string>();
			string[] array = s;
			foreach (string line in array)
			{
				if (!string.IsNullOrEmpty(line) && line.Contains("=") && line[0] != '#')
				{
					int index = line.IndexOf('=');
					string key = line.Substring(0, index);
					string value = line.Substring(index + 1);
					parameters[key] = value;
				}
			}
			HOST = parameters["HOST"];
			API_PORT = int.Parse(parameters["API_PORT"]);
			TCP_PORT = int.Parse(parameters["TCP_PORT"]);
			TCP_TG102_PORT = int.Parse(parameters["TCP_TG102_PORT"]);
			TCP_EV04_PORT = int.Parse(parameters["TCP_EV04_PORT"]);
			TCP_C05_PORT = int.Parse(parameters["TCP_C05_PORT"]);
			if (parameters.ContainsKey("TCP_PROTRACK_PORT"))
			{
				TCP_PROTRACK_PORT = int.Parse(parameters["TCP_PROTRACK_PORT"]);
			}
			if (parameters.ContainsKey("TCP_COMMON_PORT"))
			{
				TCP_COMMON_PORT = int.Parse(parameters["TCP_COMMON_PORT"]);
			}
			MYSQL_CONNECTION_STRING = parameters["MYSQL_CONNECTION_STRING"];
			TOPGPS_CONNECTION_STRING = (parameters.ContainsKey("TOPGPS_CONNECTION_STRING") ? parameters["TOPGPS_CONNECTION_STRING"] : string.Empty);
			POSTGIS_CONNECTION_STRING = parameters["POSTGIS_CONNECTION_STRING"];
			MONGODB_CONNECTION_STRING = parameters["MONGODB_CONNECTION_STRING"];
			if (parameters.ContainsKey("DB_UPDATE_PATH"))
			{
				DB_UPDATE_PATH = parameters["DB_UPDATE_PATH"];
			}
			if (parameters.ContainsKey("TCP_IDLE_CLEANUP_ENABLED"))
			{
				TCP_IDLE_CLEANUP_ENABLED = bool.Parse(parameters["TCP_IDLE_CLEANUP_ENABLED"]);
			}
			if (parameters.ContainsKey("TCP_IDLE_TIMEOUT_SECONDS"))
			{
				TCP_IDLE_TIMEOUT_SECONDS = int.Parse(parameters["TCP_IDLE_TIMEOUT_SECONDS"]);
			}
			if (parameters.ContainsKey("GOOGLE_GEO_API_KEY"))
			{
				GOOGLE_GEO_API_KEY = parameters["GOOGLE_GEO_API_KEY"];
				GoogleGeoAPI.Initialize(GOOGLE_GEO_API_KEY);
				Console.WriteLine("-->  GOOGLE_GEO_API INITIALIZED");
			}
			else
			{
				Console.WriteLine("-->  GOOGLE_GEO_API_KEY not configured, WiFi/LBS positioning will be disabled");
			}
			string c08BootstrapServers = (parameters.ContainsKey("C08_KAFKA_SERVERS") ? parameters["C08_KAFKA_SERVERS"] : string.Empty);
			string c08ProviderId = (parameters.ContainsKey("C08_PROVIDER_ID") ? parameters["C08_PROVIDER_ID"] : string.Empty);
			string c08TaxCode = (parameters.ContainsKey("C08_TAX_CODE") ? parameters["C08_TAX_CODE"] : string.Empty);
			string c08CompanyName = (parameters.ContainsKey("C08_COMPANY_NAME") ? parameters["C08_COMPANY_NAME"] : string.Empty);
			bool c08Enabled = C08TransferService.Initialize(c08BootstrapServers, c08ProviderId, c08TaxCode, c08CompanyName);
			Console.WriteLine();
			Console.WriteLine("*****************************************************************************************");
			Console.WriteLine("-->  API LISTIEN ON http://" + HOST + ":" + API_PORT + "/");
			Console.WriteLine("-->  TCP_TG102 LISTIEN ON http://" + HOST + ":" + TCP_TG102_PORT + "/");
			Console.WriteLine("-->  TCP_EV04 LISTIEN ON http://" + HOST + ":" + TCP_EV04_PORT + "/");
			Console.WriteLine("-->  TCO_C05 LISTIEN ON http://" + HOST + ":" + TCP_C05_PORT + "/");
			Console.WriteLine("-->  TCP_PROTRACK LISTIEN ON http://" + HOST + ":" + TCP_PROTRACK_PORT + "/");
			Console.WriteLine("-->  TCP_COMMON LISTIEN ON http://" + HOST + ":" + TCP_COMMON_PORT + "/");
			Console.WriteLine("-->  API RUNNING ON VERSION " + Constants.APP_VERSION);
			if (TCP_IDLE_CLEANUP_ENABLED)
			{
				Console.WriteLine("-->  TCP IDLE CLEANUP ENABLED - closing connections idle > " + TcpIdleConnectionReaper.GetIdleTimeoutSeconds() + "s, every 5 minutes");
			}
			else
			{
				Console.WriteLine("-->  TCP IDLE CLEANUP DISABLED (set TCP_IDLE_CLEANUP_ENABLED=true in config to enable)");
			}
			if (c08Enabled)
			{
				Console.WriteLine("-->  C08 TRANSFER ENABLED - ProviderID: " + c08ProviderId + " | Topic: GSHT_" + c08ProviderId);
			}
			else
			{
				Console.WriteLine("-->  C08 TRANSFER DISABLED (set C08_KAFKA_SERVERS and C08_PROVIDER_ID in config to enable)");
			}
			Console.WriteLine("*****************************************************************************************");
		}
		catch (Exception ex)
		{
			Console.WriteLine(ex.Message);
			throw new Exception("critical exception. System config file notfound or error " + ex.Message);
		}
	}

	public static bool CheckAllConnection()
	{
		bool result = true;
		try
		{
			using MySqlConnection mySqlConnection = new MySqlConnection(MYSQL_CONNECTION_STRING);
			mySqlConnection.Open();
			WriteLine("MYSQL_CONNECTION SUCCESSFULLY!");
		}
		catch (Exception ex3)
		{
			Logger.PrintError("MYSQL_CONNECTION " + ex3.Message);
			result = false;
		}
		try
		{
			MongoClient dbClient = new MongoClient(MONGODB_CONNECTION_STRING);
			string lastpath = MONGODB_CONNECTION_STRING.Split('/').Last();
			string dbName = lastpath.Split('?')[0];
			mongoDb = dbClient.GetDatabase(dbName);
			WriteLine("MONGODB_CONNECTION SUCCESSFULLY!");
		}
		catch (Exception ex2)
		{
			Logger.PrintError("MONGODB_CONNECTION " + ex2.Message);
			result = false;
		}
		try
		{
			using NpgsqlConnection connection = new NpgsqlConnection(POSTGIS_CONNECTION_STRING);
			connection.Open();
			WriteLine("POSTGIS_CONNECTION SUCCESSFULLY!");
		}
		catch (Exception ex)
		{
			Logger.PrintError("POSTGIS_CONNECTION " + ex.Message);
		}
		return result;
	}

	public static void WriteLine(string content)
	{
		Console.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
	}

	public static void ProcessMergeDB()
	{
	}

	public static void InsertOtherDB()
	{
		List<string> db_folders = new List<string> { "gps.vnetgps.com", "topgps", "vitrioto.com", "vnetgps.com" };
		for (int i = 0; i < db_folders.Count; i++)
		{
			string db_folder = db_folders[i];
			string connectionString = MYSQL_CONNECTION_STRING.Replace("DATABASE=vitrioto", "DATABASE=merge_" + db_folder);
			string[] files = Directory.GetFiles(Path.Combine("data", db_folder));
			string[] array = files;
			foreach (string sqlfile in array)
			{
				if (!sqlfile.EndsWith(".sql"))
				{
					continue;
				}
				string table_name = Path.GetFileNameWithoutExtension(sqlfile);
				string[] fileLines = File.ReadAllLines(sqlfile);
				List<string> fileContents = new List<string>();
				for (int k = 0; k < fileLines.Length / 5000 + 1; k++)
				{
					string fileContent = string.Join("\n", fileLines.Skip(k * 5000).Take(5000));
					fileContent = fileContent.Replace("'0000-00-00 00:00:00'", "'1970-01-01 00:00:00'");
					fileContents.Add(fileContent);
				}
				using MySqlConnection conn = new MySqlConnection(connectionString);
				conn.Open();
				MySqlTransaction myTrans = conn.BeginTransaction();
				MySqlCommand command = new MySqlCommand();
				command.Connection = conn;
				command.Transaction = myTrans;
				command.CommandType = CommandType.Text;
				Stopwatch watch = Stopwatch.StartNew();
				try
				{
					Logger.PrintLog("Prepare for update table `" + db_folder + "`." + table_name, ConsoleColor.Green);
					command.CommandText = $"SET FOREIGN_KEY_CHECKS = 0; DROP TABLE IF EXISTS `{table_name}`; SET FOREIGN_KEY_CHECKS = 1;";
					command.ExecuteNonQuery();
					Logger.PrintLog("Dropped table `" + db_folder + "`." + table_name + " !", ConsoleColor.Green);
					for (int j = 0; j < fileContents.Count; j++)
					{
						string fileContent2 = fileContents[j];
						command.CommandText = fileContent2;
						command.ExecuteNonQuery();
						Logger.PrintLog("Excuted table `" + db_folder + "`." + table_name + "` part " + (j + 1) + "/" + fileContents.Count, ConsoleColor.Green);
					}
					myTrans.Commit();
					Logger.PrintLog("Update database from backup file " + sqlfile + " done after " + Math.Round((double)watch.ElapsedMilliseconds / 1000.0, 3) + " seconds!", ConsoleColor.Green);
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
		}
	}

	public static void ProcessMergeDB02()
	{
		string excelFilePath = Path.Combine("data", "imported_users_20250804.xlsx");
		using XLWorkbook workbook = new XLWorkbook(excelFilePath);
		IXLWorksheet worksheet = workbook.Worksheet(1);
		IEnumerable<IXLRangeRow> rows = worksheet.RangeUsed().RowsUsed().Skip(1);
		using MySqlConnection connection = new MySqlConnection(MYSQL_CONNECTION_STRING);
		connection.Open();
		using MySqlTransaction transaction = connection.BeginTransaction();
		try
		{
			List<string> batchList = new List<string>();
			List<MySqlParameter> parameters = new List<MySqlParameter>();
			int rowIndex = 0;
			int batchCounter = 0;
			for (int i = 0; i < rows.Count(); i++)
			{
				IXLRangeRow row = rows.ElementAt(i);
				if (row.IsEmpty())
				{
					continue;
				}
				string account = row.Cell(1).GetString().Trim();
				string fullName = row.Cell(2).GetString().Trim();
				string subAccount = row.Cell(3).GetString().Trim();
				string role = row.Cell(4).GetString().Trim();
				string phoneNumber = row.Cell(5).GetString().Trim();
				string email = row.Cell(6).GetString().Trim();
				string distributor = row.Cell(7).GetString().Trim();
				string createdBy = row.Cell(8).GetString().Trim();
				string createdAtStr = row.Cell(9).GetString().Trim();
				string status = row.Cell(10).GetString().Trim();
				string suffix = "_" + rowIndex;
				batchList.Add($"(@account{suffix}, @fullName{suffix}, @subAccount{suffix}, @role{suffix}, @phoneNumber{suffix}, @email{suffix}, @distributor{suffix}, @createdBy{suffix}, @createdAt{suffix}, @status{suffix})");
				parameters.Add(new MySqlParameter("@account" + suffix, account));
				parameters.Add(new MySqlParameter("@fullName" + suffix, fullName));
				parameters.Add(new MySqlParameter("@subAccount" + suffix, subAccount));
				parameters.Add(new MySqlParameter("@role" + suffix, role));
				parameters.Add(new MySqlParameter("@phoneNumber" + suffix, phoneNumber));
				parameters.Add(new MySqlParameter("@email" + suffix, email));
				parameters.Add(new MySqlParameter("@distributor" + suffix, distributor));
				parameters.Add(new MySqlParameter("@createdBy" + suffix, createdBy));
				parameters.Add(new MySqlParameter("@createdAt" + suffix, createdAtStr));
				parameters.Add(new MySqlParameter("@status" + suffix, status));
				rowIndex++;
				batchCounter++;
				if (batchCounter >= 500 || i == rows.Count() - 1)
				{
					string query = "INSERT INTO imported_users_20250804  \r\n                                        (account, full_name, sub_account, role, phone_number, email, distributor, created_by, created_at, status)\r\n                                        VALUES " + string.Join(", ", batchList);
					using (MySqlCommand cmd = new MySqlCommand(query, connection, transaction))
					{
						cmd.Parameters.AddRange(parameters.ToArray());
						cmd.ExecuteNonQuery();
					}
					batchList.Clear();
					parameters.Clear();
					batchCounter = 0;
				}
			}
			transaction.Commit();
			Console.WriteLine("✅ Import thành công theo từng batch.");
		}
		catch (Exception ex)
		{
			transaction.Rollback();
			Console.WriteLine("❌ Lỗi khi import: " + ex.Message);
		}
	}

	public static void ProcessMergeDB03()
	{
		string excelFilePath = Path.Combine("data", "imported_devices_20250809.xlsx");
		using XLWorkbook workbook = new XLWorkbook(excelFilePath);
		IXLWorksheet worksheet = workbook.Worksheet(1);
		IEnumerable<IXLRangeRow> rows = worksheet.RangeUsed().RowsUsed().Skip(1);
		using MySqlConnection connection = new MySqlConnection(MYSQL_CONNECTION_STRING);
		connection.Open();
		using MySqlTransaction transaction = connection.BeginTransaction();
		try
		{
			List<string> batchList = new List<string>();
			List<MySqlParameter> parameters = new List<MySqlParameter>();
			int rowIndex = 0;
			int batchCounter = 0;
			for (int i = 0; i < rows.Count(); i++)
			{
				IXLRangeRow row = rows.ElementAt(i);
				if (row.IsEmpty())
				{
					continue;
				}
				string account = row.Cell(2).GetString().Trim();
				string subAccount = row.Cell(3).GetString().Trim();
				string vehicleCode = row.Cell(4).GetString().Trim();
				string imei = row.Cell(5).GetString().Trim();
				string simNumber = row.Cell(6).GetString().Trim();
				string deviceType = row.Cell(7).GetString().Trim();
				string distributor = row.Cell(8).GetString().Trim();
				string activatedStr = row.Cell(9).GetString().Trim();
				DateTime activatedAt = DateTime.MinValue;
				DateTime.TryParseExact(activatedStr, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out activatedAt);
				string suffix = "_" + rowIndex;
				batchList.Add($"(@account{suffix}, @sub{suffix}, @vehicle{suffix}, @imei{suffix}, @sim{suffix}, @type{suffix}, @distributor{suffix}, @activated{suffix})");
				parameters.Add(new MySqlParameter("@account" + suffix, account));
				parameters.Add(new MySqlParameter("@sub" + suffix, subAccount));
				parameters.Add(new MySqlParameter("@vehicle" + suffix, vehicleCode));
				parameters.Add(new MySqlParameter("@imei" + suffix, imei));
				parameters.Add(new MySqlParameter("@sim" + suffix, simNumber));
				parameters.Add(new MySqlParameter("@type" + suffix, deviceType));
				parameters.Add(new MySqlParameter("@distributor" + suffix, distributor));
				parameters.Add(new MySqlParameter("@activated" + suffix, activatedAt.ToString("yyyy-MM-dd HH:mm:ss")));
				rowIndex++;
				batchCounter++;
				if (batchCounter >= 500 || i == rows.Count() - 1)
				{
					string query = "\r\n                                        INSERT INTO imported_devices_20250809 \r\n                                        (account, sub_account, vehicle_code, imei, sim_number, device_type, distributor, activated_at)\r\n                                        VALUES " + string.Join(", ", batchList);
					using (MySqlCommand cmd = new MySqlCommand(query, connection, transaction))
					{
						cmd.Parameters.AddRange(parameters.ToArray());
						cmd.ExecuteNonQuery();
						Console.WriteLine($"✅ Đã import {batchCounter} bản ghi vào bảng imported_devices_20250809.");
					}
					batchList.Clear();
					parameters.Clear();
					batchCounter = 0;
				}
			}
			transaction.Commit();
			Console.WriteLine("✅ Import thành công theo từng batch.");
		}
		catch (Exception ex)
		{
			transaction.Rollback();
			Console.WriteLine("❌ Lỗi khi import: " + ex.Message);
		}
	}

	public static void ProcessMergeDB04()
	{
		string excelFilePath = Path.Combine("data", "imported_devices_20250811.xlsx");
		using XLWorkbook workbook = new XLWorkbook(excelFilePath);
		IXLWorksheet worksheet = workbook.Worksheet(1);
		IEnumerable<IXLRangeRow> rows = worksheet.RangeUsed().RowsUsed().Skip(1);
		using MySqlConnection connection = new MySqlConnection(MYSQL_CONNECTION_STRING);
		connection.Open();
		using MySqlTransaction transaction = connection.BeginTransaction();
		try
		{
			List<string> batchList = new List<string>();
			List<MySqlParameter> parameters = new List<MySqlParameter>();
			int rowIndex = 0;
			int batchCounter = 0;
			for (int i = 0; i < rows.Count(); i++)
			{
				IXLRangeRow row = rows.ElementAt(i);
				if (row.IsEmpty())
				{
					continue;
				}
				string imei = row.Cell(1).GetString().Trim();
				string username = row.Cell(2).GetString().Trim();
				string sub_username = row.Cell(3).GetString().Trim();
				string devtype_name = row.Cell(4).GetString().Trim();
				string cartype_name = row.Cell(5).GetString().Trim();
				string simno = row.Cell(6).GetString().Trim();
				string simtype_name = row.Cell(7).GetString().Trim();
				string devname = row.Cell(8).GetString().Trim();
				string vehicle_plate = row.Cell(9).GetString().Trim();
				string agent = row.Cell(10).GetString().Trim();
				string vin_no = row.Cell(11).GetString().Trim();
				string pro_name = row.Cell(12).GetString().Trim();
				string suffix = "_" + rowIndex;
				batchList.Add($"(@imei{suffix}, @username{suffix}, @sub_username{suffix}, @devtype_name{suffix}, @cartype_name{suffix}, @simno{suffix}, @simtype_name{suffix}, @devname{suffix}, @vehicle_plate{suffix}, @agent{suffix}, @vin_no{suffix}, @pro_name{suffix})");
				parameters.Add(new MySqlParameter("@imei" + suffix, imei));
				parameters.Add(new MySqlParameter("@username" + suffix, username));
				parameters.Add(new MySqlParameter("@sub_username" + suffix, sub_username));
				parameters.Add(new MySqlParameter("@devtype_name" + suffix, devtype_name));
				parameters.Add(new MySqlParameter("@cartype_name" + suffix, cartype_name));
				parameters.Add(new MySqlParameter("@simno" + suffix, simno));
				parameters.Add(new MySqlParameter("@simtype_name" + suffix, simtype_name));
				parameters.Add(new MySqlParameter("@devname" + suffix, devname));
				parameters.Add(new MySqlParameter("@vehicle_plate" + suffix, vehicle_plate));
				parameters.Add(new MySqlParameter("@agent" + suffix, agent));
				parameters.Add(new MySqlParameter("@vin_no" + suffix, vin_no));
				parameters.Add(new MySqlParameter("@pro_name" + suffix, pro_name));
				rowIndex++;
				batchCounter++;
				if (batchCounter >= 500 || i == rows.Count() - 1)
				{
					string query = "\r\n                                INSERT INTO imported_devices_20250811 \r\n                                (imei, username, sub_username, devtype_name, cartype_name, simno, simtype_name, devname, vehicle_plate, agent, vin_no, pro_name)\r\n                                VALUES " + string.Join(", ", batchList);
					using (MySqlCommand cmd = new MySqlCommand(query, connection, transaction))
					{
						cmd.Parameters.AddRange(parameters.ToArray());
						cmd.ExecuteNonQuery();
						Console.WriteLine($"✅ Đã import {batchCounter} bản ghi vào bảng imported_devices_20250811.");
					}
					batchList.Clear();
					parameters.Clear();
					batchCounter = 0;
				}
			}
			transaction.Commit();
			Console.WriteLine("✅ Import thành công theo từng batch.");
		}
		catch (Exception ex)
		{
			transaction.Rollback();
			Console.WriteLine("❌ Lỗi khi import: " + ex.Message);
		}
	}

	public static void ProcessMergeDB05()
	{
		string excelFilePath = Path.Combine("data", "imported_devices_20250812.xlsx");
		using XLWorkbook workbook = new XLWorkbook(excelFilePath);
		IXLWorksheet worksheet = workbook.Worksheet(1);
		IEnumerable<IXLRangeRow> rows = worksheet.RangeUsed().RowsUsed().Skip(1);
		using MySqlConnection connection = new MySqlConnection(MYSQL_CONNECTION_STRING);
		connection.Open();
		using MySqlTransaction transaction = connection.BeginTransaction();
		try
		{
			List<string> batchList = new List<string>();
			List<MySqlParameter> parameters = new List<MySqlParameter>();
			int rowIndex = 0;
			int batchCounter = 0;
			for (int i = 0; i < rows.Count(); i++)
			{
				IXLRangeRow row = rows.ElementAt(i);
				if (row.IsEmpty())
				{
					continue;
				}
				string imei = row.Cell(2).GetString().Trim();
				string nextpaytimeStr = row.Cell(3).GetString().Trim();
				DateTime nextpaytime = DateTime.MinValue;
				DateTime.TryParseExact(nextpaytimeStr, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out nextpaytime);
				string suffix = "_" + rowIndex;
				batchList.Add($"(@imei{suffix}, @nextpaytime{suffix})");
				parameters.Add(new MySqlParameter("@imei" + suffix, imei));
				parameters.Add(new MySqlParameter("@nextpaytime" + suffix, nextpaytime.ToString("yyyy-MM-dd HH:mm:ss")));
				rowIndex++;
				batchCounter++;
				if (batchCounter >= 500 || i == rows.Count() - 1)
				{
					string query = "\r\n                                        INSERT INTO imported_devices_20250812 (imei, nextpaytime)\r\n                                        VALUES " + string.Join(", ", batchList);
					using (MySqlCommand cmd = new MySqlCommand(query, connection, transaction))
					{
						cmd.Parameters.AddRange(parameters.ToArray());
						cmd.ExecuteNonQuery();
						Console.WriteLine($"✅ Đã import {batchCounter} bản ghi vào bảng imported_devices_20250812.");
					}
					batchList.Clear();
					parameters.Clear();
					batchCounter = 0;
				}
			}
			transaction.Commit();
			Console.WriteLine("✅ Import thành công theo từng batch.");
		}
		catch (Exception ex)
		{
			transaction.Rollback();
			Console.WriteLine("❌ Lỗi khi import: " + ex.Message);
		}
	}

	public static void ProcessMergeDB06()
	{
		List<string> datetime_formats = new List<string> { "yyyy-MM-dd" };
		string excelFilePath = Path.Combine("data", "imported_devices_20250824.xlsx");
		using XLWorkbook workbook = new XLWorkbook(excelFilePath);
		IXLWorksheet worksheet = workbook.Worksheet(1);
		IEnumerable<IXLRangeRow> rows = worksheet.RangeUsed().RowsUsed().Skip(1);
		using MySqlConnection connection = new MySqlConnection(MYSQL_CONNECTION_STRING);
		connection.Open();
		using MySqlTransaction transaction = connection.BeginTransaction();
		int stt = 0;
		try
		{
			List<string> batchList = new List<string>();
			List<MySqlParameter> parameters = new List<MySqlParameter>();
			int rowIndex = 0;
			int batchCounter = 0;
			for (int i = 0; i < rows.Count(); i++)
			{
				IXLRangeRow row = rows.ElementAt(i);
				if (row.IsEmpty())
				{
					continue;
				}
				stt = row.Cell(1).GetValue<int>();
				string username = row.Cell(2).GetString().Trim();
				string sub_username = row.Cell(3).GetString().Trim();
				string devname = row.Cell(4).GetString().Trim();
				string vehicle_plate = row.Cell(5).GetString().Trim();
				string vin_no = row.Cell(6).GetString().Trim();
				string devtype = row.Cell(7).GetString().Trim();
				string devtype_name = row.Cell(8).GetString().Trim();
				string imei = row.Cell(9).GetString().Trim();
				string simno = row.Cell(10).GetString().Trim();
				string simtype_name = row.Cell(11).GetString().Trim();
				string agent = row.Cell(12).GetString().Trim();
				string strnpt = row.Cell(13).GetString().Trim();
				DateTime? nextpaytime = DateTimeHelper.TryParseFromStringFormats(strnpt, datetime_formats);
				int? cartype = (row.Cell(14).IsEmpty() ? null : row.Cell(14).GetValue<int?>());
				string cartype_name = row.Cell(15).GetString().Trim();
				int? pro_id_qcvn31 = (row.Cell(16).IsEmpty() ? null : row.Cell(16).GetValue<int?>());
				string pro_name = row.Cell(17).GetString().Trim();
				string activeStr = row.Cell(18).GetString().Trim();
				int active = (activeStr.Contains("Kích hoạt", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
				string stratd = row.Cell(19).GetString().Trim();
				DateTime? activedate = null;
				if (stratd.Contains("Kích hoạt"))
				{
					activedate = DateTime.Now;
				}
				string suffix = "_" + rowIndex;
				batchList.Add($"(@username{suffix}, @sub_username{suffix}, @devname{suffix}, @vehicle_plate{suffix}, @vin_no{suffix}, @devtype{suffix}, @devtype_name{suffix}, @imei{suffix}, @simno{suffix}, @simtype_name{suffix}, @agent{suffix}, @nextpaytime{suffix}, @cartype{suffix}, @cartype_name{suffix}, @pro_id_qcvn31{suffix}, @pro_name{suffix}, @active{suffix}, @activedate{suffix})");
				parameters.Add(new MySqlParameter("@username" + suffix, username));
				parameters.Add(new MySqlParameter("@sub_username" + suffix, sub_username));
				parameters.Add(new MySqlParameter("@devname" + suffix, devname));
				parameters.Add(new MySqlParameter("@vehicle_plate" + suffix, vehicle_plate));
				parameters.Add(new MySqlParameter("@vin_no" + suffix, vin_no));
				parameters.Add(new MySqlParameter("@devtype" + suffix, devtype));
				parameters.Add(new MySqlParameter("@devtype_name" + suffix, devtype_name));
				parameters.Add(new MySqlParameter("@imei" + suffix, imei));
				parameters.Add(new MySqlParameter("@simno" + suffix, simno));
				parameters.Add(new MySqlParameter("@simtype_name" + suffix, simtype_name));
				parameters.Add(new MySqlParameter("@agent" + suffix, agent));
				parameters.Add(new MySqlParameter("@nextpaytime" + suffix, ((object)nextpaytime) ?? DBNull.Value));
				parameters.Add(new MySqlParameter("@cartype" + suffix, ((object)cartype) ?? DBNull.Value));
				parameters.Add(new MySqlParameter("@cartype_name" + suffix, cartype_name));
				parameters.Add(new MySqlParameter("@pro_id_qcvn31" + suffix, ((object)pro_id_qcvn31) ?? DBNull.Value));
				parameters.Add(new MySqlParameter("@pro_name" + suffix, pro_name));
				parameters.Add(new MySqlParameter("@active" + suffix, active));
				parameters.Add(new MySqlParameter("@activedate" + suffix, ((object)activedate) ?? DBNull.Value));
				rowIndex++;
				batchCounter++;
				if (batchCounter >= 100 || i == rows.Count() - 1)
				{
					string query = "\r\n                                INSERT INTO imported_devices_20250824 \r\n                                (username, sub_username, devname, vehicle_plate, vin_no, devtype, devtype_name, imei, simno, simtype_name, agent, nextpaytime, cartype, cartype_name, pro_id_qcvn31, pro_name, active, activedate)\r\n                                VALUES " + string.Join(", ", batchList) + " ON DUPLICATE KEY UPDATE nextpaytime=VALUES(nextpaytime)";
					using (MySqlCommand cmd = new MySqlCommand(query, connection, transaction))
					{
						cmd.Parameters.AddRange(parameters.ToArray());
						cmd.ExecuteNonQuery();
						Console.WriteLine($"✅ Đã import {batchCounter} bản ghi vào bảng imported_devices_20250824.");
					}
					batchList.Clear();
					parameters.Clear();
					batchCounter = 0;
				}
			}
			transaction.Commit();
			Console.WriteLine("✅ Import thành công theo từng batch.");
		}
		catch (Exception ex)
		{
			transaction.Rollback();
			Console.WriteLine("❌ Lỗi khi import: " + ex.ToString());
		}
	}

	public static List<ZData> TakeZDataFromTopgps(string imei, DateTime date)
	{
		List<ZData> zdatas = new List<ZData>();
		long device_id = 0L;
		if (DataPool.deviceImeiMaps.ContainsKey(imei))
		{
			device_id = DataPool.deviceImeiMaps[imei];
		}
		else
		{
			Logger.PrintError("Device IMEI " + imei + " not found in vitrioto database");
		}
		if (device_id > 0)
		{
			DeviceInfo device = DataPool.listDevices[device_id];
			long fromTimestampUtc = new DateTimeOffset(date).ToUnixTimeSeconds();
			long toTimestampUtc = new DateTimeOffset(date.AddDays(1.0)).ToUnixTimeSeconds();
			string table_name = "tbl_zdata_" + imei.Substring(imei.Length - 3);
			string sql = "SELECT * FROM " + table_name + " WHERE device_imei = @imei AND timestamp_utc BETWEEN @from AND @to ORDER BY timestamp_utc ASC;";
			using MySqlConnection conn = new MySqlConnection(TOPGPS_CONNECTION_STRING);
			conn.Open();
			using MySqlCommand cmd = new MySqlCommand(sql, conn);
			cmd.Parameters.Add("@imei", MySqlDbType.VarChar).Value = imei ?? string.Empty;
			cmd.Parameters.Add("@from", MySqlDbType.Int64).Value = fromTimestampUtc;
			cmd.Parameters.Add("@to", MySqlDbType.Int64).Value = toTimestampUtc;
			using MySqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				ZData z = new ZData(reader, device_id);
				z.username = device.User.UserName;
				zdatas.Add(z);
			}
		}
		return zdatas;
	}

	public static List<ZSpeed> TakeZspeedFromTopgps(string imei, DateTime date)
	{
		List<ZSpeed> zspeeds = new List<ZSpeed>();
		long device_id = 0L;
		if (DataPool.deviceImeiMaps.ContainsKey(imei))
		{
			device_id = DataPool.deviceImeiMaps[imei];
		}
		else
		{
			Logger.PrintError("Device IMEI " + imei + " not found in vitrioto database");
		}
		if (device_id > 0)
		{
			DeviceInfo device = DataPool.listDevices[device_id];
			long fromTimestampUtc = new DateTimeOffset(date).ToUnixTimeSeconds();
			long toTimestampUtc = new DateTimeOffset(date.AddDays(1.0)).ToUnixTimeSeconds();
			string table_name = "tbl_zspeed_" + imei.Substring(imei.Length - 3);
			string sql = "SELECT * FROM " + table_name + " WHERE device_imei = @imei AND timestamp_utc BETWEEN @from AND @to ORDER BY timestamp_utc ASC;";
			using MySqlConnection conn = new MySqlConnection(TOPGPS_CONNECTION_STRING);
			conn.Open();
			using MySqlCommand cmd = new MySqlCommand(sql, conn);
			cmd.Parameters.Add("@imei", MySqlDbType.VarChar).Value = imei ?? string.Empty;
			cmd.Parameters.Add("@from", MySqlDbType.Int64).Value = fromTimestampUtc;
			cmd.Parameters.Add("@to", MySqlDbType.Int64).Value = toTimestampUtc;
			using MySqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				ZSpeed z = new ZSpeed(reader, device_id);
				z.username = device.User.UserName;
				zspeeds.Add(z);
			}
		}
		return zspeeds;
	}

	public static void TakeDataFromTopgpsbyImeiFromto(string imei, DateTime date)
	{
		List<string> collectionList = mongoDb.ListCollectionNames().ToList();
		InsertManyOptions options = new InsertManyOptions
		{
			IsOrdered = false
		};
		List<ZData> zdatas = TakeZDataFromTopgps(imei, date);
		if (zdatas.Count > 0)
		{
			IMongoCollection<ZData> collection2 = null;
			string collectionName2 = "tbl_zdata_" + date.ToString("yyyyMMdd");
			collection2 = (IMongoCollection<ZData>)(collectionList.Contains(collectionName2) ? ((object)mongoDb.GetCollection<ZData>(collectionName2)) : ((object)MongoDbCommon.CreateTimeSeriesZdataCollectionByDate(date)));
			if (collection2 != null)
			{
				FilterDefinition<ZData> filter2 = Builders<ZData>.Filter.Eq("device_id", zdatas[0].device_id);
				collection2.DeleteMany(filter2);
				collection2.InsertMany(zdatas, options);
				Logger.PrintLog("Insert " + zdatas.Count + " zdata from topgps for device " + imei + " at " + date.ToString("yyyy-MM-dd"));
			}
			else
			{
				Logger.PrintError("Create collection " + collectionName2 + " failed or collection NotFound, please check MongoDB connection!");
			}
		}
		List<ZSpeed> zspeeds = TakeZspeedFromTopgps(imei, date);
		if (zspeeds.Count > 0)
		{
			IMongoCollection<ZSpeed> collection = null;
			string collectionName = "tbl_zspeed_" + date.ToString("yyyyMMdd");
			collection = (IMongoCollection<ZSpeed>)(collectionList.Contains(collectionName) ? ((object)mongoDb.GetCollection<ZSpeed>(collectionName)) : ((object)MongoDbCommon.CreateTimeSeriesZspeedCollectionByDate(date)));
			if (collection != null)
			{
				FilterDefinition<ZSpeed> filter = Builders<ZSpeed>.Filter.Eq("device_id", zspeeds[0].device_id);
				collection.DeleteMany(filter);
				collection.InsertMany(zspeeds, options);
				Logger.PrintLog("Insert " + zspeeds.Count + " zspeed from topgps for device " + imei + " at " + date.ToString("yyyy-MM-dd"));
			}
			else
			{
				Logger.PrintError("Create collection " + collectionName + " failed or collection NotFound, please check MongoDB connection!");
			}
		}
	}

	public static void TakeDataFromTopgpsThenInsertToVitrioto()
	{
		DateTime from = new DateTime(2026, 1, 1, 0, 0, 0);
		DateTime to = new DateTime(2026, 2, 1, 0, 0, 0);
		List<string> imeis = new List<string> { "003200AE16" };
		int cnt = 0;
		foreach (string imei in imeis)
		{
			DateTime date = from;
			while (date <= to)
			{
				TakeDataFromTopgpsbyImeiFromto(imei, date);
				date = date.AddDays(1.0);
			}
			cnt++;
			Logger.PrintLog($"Completed import data from topgps for device {imei}. Progress {cnt}/{imeis.Count}");
		}
	}

	public static void CopyDeviceDataFromTo(long device_id, string fromAStr, string toBStr, string fromCStr, string toDStr, bool delete_old_data = false)
	{
		DateTime fromA = DateTime.ParseExact(fromAStr, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).AddHours(7.0);
		DateTime toB = DateTime.ParseExact(toBStr, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).AddHours(7.0);
		DateTime fromC = DateTime.ParseExact(fromCStr, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).AddHours(7.0);
		DateTime toD = DateTime.ParseExact(toDStr, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture).AddHours(7.0);
		TimeSpan timeOffset = fromC - fromA;
		List<string> collectionList = mongoDb.ListCollectionNames().ToList();
		InsertManyOptions insertOptions = new InsertManyOptions
		{
			IsOrdered = false
		};
		List<ZData> zdataList = new List<ZData>();
		DateTime date2 = fromA.Date;
		while (date2 <= toB.Date)
		{
			string collectionName = "tbl_zdata_" + date2.ToString("yyyyMMdd");
			if (collectionList.Contains(collectionName))
			{
				IMongoCollection<ZData> col = mongoDb.GetCollection<ZData>(collectionName);
				FilterDefinition<ZData> filter = Builders<ZData>.Filter.Eq((ZData z) => z.device_id, device_id) & Builders<ZData>.Filter.Gte((ZData z) => z.timestamp, fromA) & Builders<ZData>.Filter.Lte((ZData z) => z.timestamp, toB);
				List<ZData> docs = col.Find(filter).ToList();
				zdataList.AddRange(docs);
			}
			date2 = date2.AddDays(1.0);
		}
		Logger.PrintLog($"[CopyDeviceData] Tìm thấy {zdataList.Count} zdata từ {fromA:yyyy-MM-dd HH:mm:ss} => {toB:yyyy-MM-dd HH:mm:ss} cho device_id={device_id}");
		foreach (ZData z2 in zdataList)
		{
			z2.id = 0L;
			z2.timestamp += timeOffset;
			z2.timestamp_utc = (int)new DateTimeOffset(z2.timestamp).ToUnixTimeSeconds();
		}
		if (delete_old_data)
		{
			DateTime date4 = fromC.Date;
			while (date4 <= toD.Date)
			{
				string collectionName5 = "tbl_zdata_" + date4.ToString("yyyyMMdd");
				if (collectionList.Contains(collectionName5))
				{
					IMongoCollection<ZData> col6 = mongoDb.GetCollection<ZData>(collectionName5);
					FilterDefinition<ZData> filter4 = Builders<ZData>.Filter.Eq((ZData z) => z.device_id, device_id) & Builders<ZData>.Filter.Gte((ZData z) => z.timestamp, fromC) & Builders<ZData>.Filter.Lte((ZData z) => z.timestamp, toD);
					DeleteResult deleted2 = col6.DeleteMany(filter4);
					Logger.PrintLog($"[CopyDeviceData] Đã xóa {deleted2.DeletedCount} zdata cũ tại {date4:yyyyMMdd} cho device_id={device_id}");
				}
				date4 = date4.AddDays(1.0);
			}
		}
		IEnumerable<IGrouping<DateTime, ZData>> zdataByDate = from z in zdataList
			group z by z.timestamp.Date;
		foreach (IGrouping<DateTime, ZData> group2 in zdataByDate)
		{
			DateTime date6 = group2.Key;
			string collectionName6 = "tbl_zdata_" + date6.ToString("yyyyMMdd");
			IMongoCollection<ZData> col5;
			if (!collectionList.Contains(collectionName6))
			{
				col5 = MongoDbCommon.CreateTimeSeriesZdataCollectionByDate(date6);
				collectionList.Add(collectionName6);
			}
			else
			{
				col5 = mongoDb.GetCollection<ZData>(collectionName6);
			}
			col5.InsertMany(group2.ToList(), insertOptions);
			Logger.PrintLog($"[CopyDeviceData] Insert {group2.Count()} zdata vào {collectionName6}");
		}
		List<ZSpeed> zspeedList = new List<ZSpeed>();
		DateTime date5 = fromA.Date;
		while (date5 <= toB.Date)
		{
			string collectionName2 = "tbl_zspeed_" + date5.ToString("yyyyMMdd");
			if (collectionList.Contains(collectionName2))
			{
				IMongoCollection<ZSpeed> col2 = mongoDb.GetCollection<ZSpeed>(collectionName2);
				FilterDefinition<ZSpeed> filter2 = Builders<ZSpeed>.Filter.Eq((ZSpeed z) => z.device_id, device_id) & Builders<ZSpeed>.Filter.Gte((ZSpeed z) => z.timestamp, fromA) & Builders<ZSpeed>.Filter.Lte((ZSpeed z) => z.timestamp, toB);
				List<ZSpeed> docs2 = col2.Find(filter2).ToList();
				zspeedList.AddRange(docs2);
			}
			date5 = date5.AddDays(1.0);
		}
		Logger.PrintLog($"[CopyDeviceData] Tìm thấy {zspeedList.Count} zspeed từ {fromA:yyyy-MM-dd HH:mm:ss} => {toB:yyyy-MM-dd HH:mm:ss} cho device_id={device_id}");
		foreach (ZSpeed z3 in zspeedList)
		{
			z3.id = 0L;
			z3.timestamp += timeOffset;
			z3.timestamp_utc = new DateTimeOffset(z3.timestamp).ToUnixTimeSeconds();
		}
		if (delete_old_data)
		{
			DateTime date3 = fromC.Date;
			while (date3 <= toD.Date)
			{
				string collectionName4 = "tbl_zspeed_" + date3.ToString("yyyyMMdd");
				if (collectionList.Contains(collectionName4))
				{
					IMongoCollection<ZSpeed> col4 = mongoDb.GetCollection<ZSpeed>(collectionName4);
					FilterDefinition<ZSpeed> filter3 = Builders<ZSpeed>.Filter.Eq((ZSpeed z) => z.device_id, device_id) & Builders<ZSpeed>.Filter.Gte((ZSpeed z) => z.timestamp, fromC) & Builders<ZSpeed>.Filter.Lte((ZSpeed z) => z.timestamp, toD);
					DeleteResult deleted = col4.DeleteMany(filter3);
					Logger.PrintLog($"[CopyDeviceData] Đã xóa {deleted.DeletedCount} zspeed cũ tại {date3:yyyyMMdd} cho device_id={device_id}");
				}
				date3 = date3.AddDays(1.0);
			}
		}
		IEnumerable<IGrouping<DateTime, ZSpeed>> zspeedByDate = from z in zspeedList
			group z by z.timestamp.Date;
		foreach (IGrouping<DateTime, ZSpeed> group in zspeedByDate)
		{
			DateTime date = group.Key;
			string collectionName3 = "tbl_zspeed_" + date.ToString("yyyyMMdd");
			IMongoCollection<ZSpeed> col3;
			if (!collectionList.Contains(collectionName3))
			{
				col3 = MongoDbCommon.CreateTimeSeriesZspeedCollectionByDate(date);
				collectionList.Add(collectionName3);
			}
			else
			{
				col3 = mongoDb.GetCollection<ZSpeed>(collectionName3);
			}
			col3.InsertMany(group.ToList(), insertOptions);
			Logger.PrintLog($"[CopyDeviceData] Insert {group.Count()} zspeed vào {collectionName3}");
		}
		Logger.PrintLog($"[CopyDeviceData] Hoàn tất copy dữ liệu device_id={device_id} từ [{fromA:yyyy-MM-dd HH:mm:ss} => {toB:yyyy-MM-dd HH:mm:ss}] sang [{fromC:yyyy-MM-dd HH:mm:ss} => {toD:yyyy-MM-dd HH:mm:ss}]");
	}

	public static List<string> TakeImeiFromTopgps(string trktime)
	{
		List<string> list = new List<string>();
		using MySqlConnection conn = new MySqlConnection(TOPGPS_CONNECTION_STRING);
		conn.Open();
		string sql = "SELECT device_imei FROM tbl_lastdata where trktime >= '" + trktime + "';";
		using MySqlCommand cmd = new MySqlCommand(sql, conn);
		using MySqlDataReader reader = cmd.ExecuteReader();
		while (reader.Read())
		{
			string imei = reader.GetString("device_imei");
			if (!list.Contains(imei))
			{
				list.Add(imei);
			}
		}
		return list;
	}
}
