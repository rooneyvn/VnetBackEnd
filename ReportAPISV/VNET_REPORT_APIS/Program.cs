using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Primitives;
using MongoDB.Driver;
using MySqlConnector;
using Npgsql;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Dao;
using VNET_REPORT_APIS.Dataflows;
using VNET_REPORT_APIS.Models;

namespace VNET_REPORT_APIS;

public class Program
{
	private static Timer aTimer;

	public static string HOST { get; set; } = "0.0.0.0";


	public static int API_PORT { get; set; } = 10000;


	public static IMongoDatabase mongoDb { get; set; }

	public static IMongoDatabase backupMongoDb { get; set; } = null;


	public static string MYSQL_CONNECTION_STRING { get; set; } = string.Empty;


	public static string POSTGIS_CONNECTION_STRING { get; set; } = string.Empty;


	public static string MONGODB_CONNECTION_STRING { get; set; } = string.Empty;


	public static string MONGODB_BACKUP_CONNECTION_STRING { get; set; } = string.Empty;


	public static void Main(string[] args)
	{
		Directory.CreateDirectory("logs");
		ReadConfig();
		if (!CheckAllConnection())
		{
			Environment.Exit(0);
		}
		MysqlCommon.MigrateCreateTableDB();
		MysqlCommon.MigrateAlterTableDB();
		MongoCommon.CreateMongoDBCollectionsIfNotExist();
		try
		{
			List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername("dnkimanhnt");
			AddressLookup._communeLocator = new CommuneLocator("Data/vn_communes.geojson");
			double lat = 12.255933;
			double lon = 109.140973;
			string fullAddress = AddressLookup.TakeAddress(lat, lon, locations);
			PrintLog($"Test Address Lookup for ({lat}, {lon}): {fullAddress}", ConsoleColor.Green);
		}
		catch (Exception ex)
		{
			PrintLog("Error initializing CommuneLocator: " + ex.Message, ConsoleColor.Red);
		}
		CreateTimer();
		CreateHostBuilder(args).Build().Run();
	}

	public static IHostBuilder CreateHostBuilder(string[] args)
	{
		return Host.CreateDefaultBuilder(args).ConfigureWebHostDefaults(delegate(IWebHostBuilder webBuilder)
		{
			webBuilder.UseStartup<Startup>().UseUrls("http://" + HOST + ":" + API_PORT + "/");
		});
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
			MYSQL_CONNECTION_STRING = parameters["MYSQL_CONNECTION_STRING"];
			POSTGIS_CONNECTION_STRING = parameters["POSTGIS_CONNECTION_STRING"];
			MONGODB_CONNECTION_STRING = parameters["MONGODB_CONNECTION_STRING"];
			if (parameters.ContainsKey("MONGODB_BACKUP_CONNECTION_STRING"))
			{
				MONGODB_BACKUP_CONNECTION_STRING = parameters["MONGODB_BACKUP_CONNECTION_STRING"];
			}
			Console.WriteLine();
			Console.WriteLine("*****************************************************************************************");
			Console.WriteLine("-->  API LISTIEN ON http://" + HOST + ":" + API_PORT + "/");
			Console.WriteLine("-->  API RUNNING ON VERSION " + Constants.api_version + " (" + Constants.whatnews + ")");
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
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Expected O, but got Unknown
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Expected O, but got Unknown
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Expected O, but got Unknown
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Expected O, but got Unknown
		bool result = true;
		try
		{
			MySqlConnection connection2 = new MySqlConnection(MYSQL_CONNECTION_STRING);
			try
			{
				((DbConnection)(object)connection2).Open();
				WriteLine("MYSQL_CONNECTION SUCCESSFULLY!");
			}
			finally
			{
				((IDisposable)connection2)?.Dispose();
			}
		}
		catch (Exception ex4)
		{
			WriteError("MYSQL_CONNECTION " + ex4.Message);
			result = false;
		}
		try
		{
			MongoClient dbClient2 = new MongoClient(MONGODB_CONNECTION_STRING);
			string dbName2 = MONGODB_CONNECTION_STRING.Split('/').Last();
			mongoDb = dbClient2.GetDatabase(dbName2, (MongoDatabaseSettings)null);
			WriteLine("MONGODB_CONNECTION SUCCESSFULLY!");
		}
		catch (Exception ex3)
		{
			WriteError("MONGODB_CONNECTION " + ex3.Message);
			result = false;
		}
		if (!string.IsNullOrEmpty(MONGODB_BACKUP_CONNECTION_STRING))
		{
			try
			{
				MongoClient dbClient = new MongoClient(MONGODB_BACKUP_CONNECTION_STRING);
				string dbName = MONGODB_BACKUP_CONNECTION_STRING.Split('/').Last();
				backupMongoDb = dbClient.GetDatabase(dbName, (MongoDatabaseSettings)null);
				WriteLine("MONGODB_BACKUP_CONNECTION SUCCESSFULLY!");
			}
			catch (Exception ex2)
			{
				WriteError("MONGODB_BACKUP_CONNECTION " + ex2.Message);
				result = false;
			}
		}
		try
		{
			NpgsqlConnection connection = new NpgsqlConnection(POSTGIS_CONNECTION_STRING);
			try
			{
				((DbConnection)(object)connection).Open();
				WriteLine("POSTGIS_CONNECTION SUCCESSFULLY!");
			}
			finally
			{
				((IDisposable)connection)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			WriteError("POSTGIS_CONNECTION " + ex.Message);
		}
		return result;
	}

	public static void WriteLine(string content)
	{
		Console.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
	}

	public static void WriteError(string content)
	{
		Console.ForegroundColor = ConsoleColor.Red;
		Console.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
		Console.ForegroundColor = ConsoleColor.White;
	}

	public static void WriteErrorLog(string content)
	{
		DateTime now = DateTime.Now;
		string savepath = Path.Combine("logs", now.ToString("yyyy-MM-dd") + "_log.txt");
		File.AppendAllText(savepath, "[" + now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
	}

	public static void WriteLog(string content, ConsoleColor consoleColor = ConsoleColor.White)
	{
		if (consoleColor != ConsoleColor.White)
		{
			Console.ForegroundColor = consoleColor;
		}
		Console.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
		if (consoleColor != ConsoleColor.White)
		{
			Console.ForegroundColor = ConsoleColor.White;
		}
	}

	public static void PrintLog(string content, ConsoleColor consoleColor = ConsoleColor.White)
	{
		if (consoleColor != ConsoleColor.White)
		{
			Console.ForegroundColor = consoleColor;
		}
		Console.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
		if (consoleColor != ConsoleColor.White)
		{
			Console.ForegroundColor = ConsoleColor.White;
		}
	}

	public static void WriteLargeRequetQuery(HttpRequest request, string content)
	{
		try
		{
			DateTime now = DateTime.Now;
			HttpContextAccessor _httpContextAccessor = new HttpContextAccessor();
			StringValues forwardedIps;
			string clientIP = ((!request.Headers.TryGetValue("X-Forwarded-For", out forwardedIps)) ? request.HttpContext.Connection.RemoteIpAddress.ToString() : forwardedIps.First());
			string savepath = Path.Combine("logs", "large_requets.txt");
			PrintLog("[" + now.ToString("yyyy-MM-dd HH:mm:ss") + "][" + clientIP + "] " + content, ConsoleColor.Red);
			File.AppendAllText(savepath, "[" + now.ToString("yyyy-MM-dd HH:mm:ss") + "][" + clientIP + "] " + content + "\r\n");
		}
		catch (Exception ex)
		{
			PrintLog("WriteLargeRequetQuery error: " + ex.Message, ConsoleColor.Red);
		}
	}
}
