using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend;

public static class Logger
{
	private static object exLock = new object();

	private static string exceptionLog = Path.Combine("txt", "exLog.txt");

	private static readonly ConcurrentDictionary<string, StreamWriter> _writerPool = new ConcurrentDictionary<string, StreamWriter>();

	private static readonly ConcurrentDictionary<string, object> _writerLocks = new ConcurrentDictionary<string, object>();

	public static void exLog(DeviceClient client, string msg)
	{
		lock (exLock)
		{
			try
			{
				FileStream fs = new FileStream(exceptionLog, FileMode.Append, FileAccess.Write);
				StreamWriter s = new StreamWriter(fs);
				s.Write("***********" + DateTime.UtcNow.AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss", new CultureInfo("en-US")) + ": ");
				if (client == null)
				{
					s.WriteLine("Device info not available");
				}
				else
				{
					s.WriteLine("Device " + client.device_imei);
				}
				s.WriteLine(msg);
				s.Close();
				fs.Close();
			}
			catch (Exception)
			{
				Console.WriteLine("Log exception failed");
			}
		}
	}

	private static void AppendToFile(string filePath, string content)
	{
		object fileLock = _writerLocks.GetOrAdd(filePath, (string _) => new object());
		lock (fileLock)
		{
			if (!_writerPool.TryGetValue(filePath, out StreamWriter writer) || !IsWriterOpen(writer, filePath))
			{
				writer?.Dispose();
				string dir = Path.GetDirectoryName(filePath);
				if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
				{
					Directory.CreateDirectory(dir);
				}
				writer = new StreamWriter(filePath, append: true, Encoding.UTF8)
				{
					AutoFlush = true
				};
				_writerPool[filePath] = writer;
			}
			writer.WriteLine(content);
		}
	}

	private static bool IsWriterOpen(StreamWriter writer, string filePath)
	{
		try
		{
			return writer.BaseStream.CanWrite;
		}
		catch
		{
			return false;
		}
	}

	public static void FlushAndCloseAllWriters()
	{
		foreach (KeyValuePair<string, StreamWriter> kvp in _writerPool)
		{
			object fileLock = _writerLocks.GetOrAdd(kvp.Key, (string _) => new object());
			lock (fileLock)
			{
				try
				{
					kvp.Value?.Dispose();
				}
				catch
				{
				}
			}
		}
		_writerPool.Clear();
	}

	public static void PrintPackageCounter()
	{
		int pps = DataPool.package_counter / 10;
		DataPool.package_counter = 0;
		int unknown_pps = DataPool.unknown_package_counter / 10;
		DataPool.unknown_package_counter = 0;
		if (pps > 0)
		{
			PrintLog($"Average packets per second now is: {pps} (pps)! Unknown: {unknown_pps} (pps)", ConsoleColor.Magenta);
		}
	}

	public static void PrintRecalculateDistanceCounter()
	{
		int count = DataPool.GetRecentlyRecalculatedDeviceCount();
		if (count > 0)
		{
			PrintLog($"Devices recalculated distance in the last hour: {count}", ConsoleColor.Magenta);
		}
	}

	public static void PrintApiProcessorTimeStats()
	{
		Dictionary<string, double> stats = ApiProcessorTimeStats.GetAvgMsPer1000InLastMinute();
		if (stats.Count != 0)
		{
			IEnumerable<string> parts = from kv in stats
				orderby kv.Key
				select $"{kv.Key}={kv.Value:F1}ms";
			PrintLog("Avg processing time per 1000 packets (last 1 min): " + string.Join(", ", parts), ConsoleColor.Magenta);
		}
	}

	public static void PrintPackageInfo(string packageType, string IMEI, string type, int length, DateTime timestamp)
	{
		if (type == "OLD")
		{
			Console.Write("[" + packageType + "][" + IMEI + "] ");
			Console.ForegroundColor = ConsoleColor.Red;
			Console.Write(type);
			Console.ForegroundColor = ConsoleColor.White;
			Console.WriteLine(" package with length = " + length + " at " + timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
		}
		else
		{
			Console.WriteLine("[" + packageType + "][" + IMEI + "] " + type + " package with length = " + length + " at " + timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
		}
	}

	public static void PrintPackageInfoWithProcessor(string processor, string packageType, string IMEI, string type, int length, DateTime timestamp)
	{
		if (type == "OLD")
		{
			Console.Write("[" + processor + "][" + packageType + "][" + IMEI + "] ");
			Console.ForegroundColor = ConsoleColor.Red;
			Console.Write(type);
			Console.ForegroundColor = ConsoleColor.White;
			Console.WriteLine(" package with length = " + length + " at " + timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
		}
		else
		{
			Console.WriteLine("[" + packageType + "][" + IMEI + "] " + type + " package with length = " + length + " at " + timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
		}
	}

	public static void PrintHandleInfoByPacketType(string packet_type, int packet_count, int undefined_device_count, int parse_error_device_count)
	{
		Console.Write("[" + packet_type + "] Received total ");
		Console.ForegroundColor = ConsoleColor.Yellow;
		Console.Write(packet_count);
		Console.ForegroundColor = ConsoleColor.White;
		Console.Write(" packets since the last storage step");
		if (undefined_device_count > 0)
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.Write(" (" + undefined_device_count + " undefined) ");
			Console.ForegroundColor = ConsoleColor.White;
		}
		if (parse_error_device_count > 0)
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.Write(" (" + parse_error_device_count + " parse error) ");
			Console.ForegroundColor = ConsoleColor.White;
		}
		Console.WriteLine();
	}

	public static void PrintPacketTypeInfo(string packet_type, int packet_count, int undefined_device_count, int parse_error_device_count)
	{
		Console.Write(packet_type + " (");
		Console.ForegroundColor = ConsoleColor.Yellow;
		Console.Write(packet_count);
		if (undefined_device_count > 0)
		{
			Console.ForegroundColor = ConsoleColor.Cyan;
			Console.Write(" " + undefined_device_count);
		}
		if (parse_error_device_count > 0)
		{
			Console.ForegroundColor = ConsoleColor.Red;
			Console.Write(" " + parse_error_device_count);
		}
		Console.ForegroundColor = ConsoleColor.White;
		Console.Write(")");
	}

	public static void PrintSystemLogInfoInfo(Dictionary<string, int> currentLogInfo, string insertLog)
	{
		int totalPackets = currentLogInfo["TCP"] + currentLogInfo["KAFKA"] + currentLogInfo["RABBIT"] + currentLogInfo["EV04"] + currentLogInfo["PROTRACK"] + currentLogInfo["WETRACK"] + currentLogInfo["C05"] + currentLogInfo["AITHINGS"] + currentLogInfo["SMBOX"] + currentLogInfo["OTHER"];
		Console.WriteLine("-----------------------------------------------------------------------------------------");
		Console.Write("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] Received total ");
		Console.ForegroundColor = ConsoleColor.Yellow;
		Console.Write(totalPackets);
		Console.ForegroundColor = ConsoleColor.White;
		Console.WriteLine(" packets, includes: ");
		Console.Write("=> ");
		if (currentLogInfo["TCP"] > 0)
		{
			PrintPacketTypeInfo("TCP", currentLogInfo["TCP"], currentLogInfo["TCP_UNDEFINED"], currentLogInfo["TCP_PARSE_ERROR"]);
			Console.Write(", ");
		}
		if (currentLogInfo["KAFKA"] > 0)
		{
			PrintPacketTypeInfo("KAFKA", currentLogInfo["KAFKA"], currentLogInfo["KAFKA_UNDEFINED"], currentLogInfo["KAFKA_PARSE_ERROR"]);
			Console.Write(", ");
		}
		if (currentLogInfo["RABBIT"] > 0)
		{
			PrintPacketTypeInfo("RABBIT-TCP", currentLogInfo["RABBIT"], currentLogInfo["RABBIT_UNDEFINED"], currentLogInfo["RABBIT_PARSE_ERROR"]);
			Console.Write(", ");
		}
		if (currentLogInfo["EV04"] > 0)
		{
			PrintPacketTypeInfo("EV04", currentLogInfo["EV04"], currentLogInfo["EV04_UNDEFINED"], currentLogInfo["EV04_PARSE_ERROR"]);
			Console.Write(", ");
		}
		if (currentLogInfo["PROTRACK"] > 0)
		{
			PrintPacketTypeInfo("PROTRACK", currentLogInfo["PROTRACK"], currentLogInfo["PROTRACK_UNDEFINED"], currentLogInfo["PROTRACK_PARSE_ERROR"]);
			Console.Write(", ");
		}
		if (currentLogInfo["WETRACK"] > 0)
		{
			PrintPacketTypeInfo("WETRACK", currentLogInfo["WETRACK"], currentLogInfo["WETRACK_UNDEFINED"], currentLogInfo["WETRACK_PARSE_ERROR"]);
			Console.Write(", ");
		}
		if (currentLogInfo["AITHINGS"] > 0)
		{
			PrintPacketTypeInfo("AITHINGS", currentLogInfo["AITHINGS"], currentLogInfo["AITHINGS_UNDEFINED"], currentLogInfo["AITHINGS_PARSE_ERROR"]);
			Console.Write(", ");
		}
		if (currentLogInfo["SMBOX"] > 0)
		{
			PrintPacketTypeInfo("SMBOX", currentLogInfo["SMBOX"], currentLogInfo["SMBOX_UNDEFINED"], currentLogInfo["SMBOX_PARSE_ERROR"]);
			Console.Write(", ");
		}
		if (currentLogInfo["OTHER"] > 0)
		{
			PrintPacketTypeInfo("OTHER", currentLogInfo["OTHER"], currentLogInfo["OTHER_UNDEFINED"], currentLogInfo["OTHER_PARSE_ERROR"]);
		}
		Console.WriteLine();
		Console.ForegroundColor = ConsoleColor.Yellow;
		Console.WriteLine("=> " + insertLog);
		Console.ForegroundColor = ConsoleColor.White;
	}

	public static void ClearSystemLogInfo()
	{
		ConcurrentDictionary<string, int> concurrentDictionary = new ConcurrentDictionary<string, int>();
		concurrentDictionary["TCP"] = 0;
		concurrentDictionary["TCP_UNDEFINED"] = 0;
		concurrentDictionary["TCP_PARSE_ERROR"] = 0;
		concurrentDictionary["AITHINGS"] = 0;
		concurrentDictionary["AITHINGS_UNDEFINED"] = 0;
		concurrentDictionary["AITHINGS_PARSE_ERROR"] = 0;
		concurrentDictionary["SMBOX"] = 0;
		concurrentDictionary["SMBOX_UNDEFINED"] = 0;
		concurrentDictionary["SMBOX_PARSE_ERROR"] = 0;
		concurrentDictionary["KAFKA"] = 0;
		concurrentDictionary["KAFKA_UNDEFINED"] = 0;
		concurrentDictionary["KAFKA_PARSE_ERROR"] = 0;
		concurrentDictionary["RABBIT"] = 0;
		concurrentDictionary["RABBIT_UNDEFINED"] = 0;
		concurrentDictionary["RABBIT_PARSE_ERROR"] = 0;
		concurrentDictionary["EV04"] = 0;
		concurrentDictionary["EV04_UNDEFINED"] = 0;
		concurrentDictionary["EV04_PARSE_ERROR"] = 0;
		concurrentDictionary["PROTRACK"] = 0;
		concurrentDictionary["PROTRACK_UNDEFINED"] = 0;
		concurrentDictionary["PROTRACK_PARSE_ERROR"] = 0;
		concurrentDictionary["WETRACK"] = 0;
		concurrentDictionary["WETRACK_UNDEFINED"] = 0;
		concurrentDictionary["WETRACK_PARSE_ERROR"] = 0;
		concurrentDictionary["C05"] = 0;
		concurrentDictionary["C05_UNDEFINED"] = 0;
		concurrentDictionary["C05_PARSE_ERROR"] = 0;
		concurrentDictionary["SMBOX"] = 0;
		concurrentDictionary["SMBOX_UNDEFINED"] = 0;
		concurrentDictionary["SMBOX_PARSE_ERROR"] = 0;
		concurrentDictionary["OTHER"] = 0;
		concurrentDictionary["OTHER_UNDEFINED"] = 0;
		concurrentDictionary["OTHER_PARSE_ERROR"] = 0;
		DataPool.systemLogInfo = concurrentDictionary;
	}

	public static void PrintPackageParseError(string packageType, string IMEI, string error)
	{
		Console.ForegroundColor = ConsoleColor.Red;
		Console.WriteLine("[" + packageType + "][" + IMEI + "]" + error);
		Console.ForegroundColor = ConsoleColor.White;
	}

	public static void WriteErrorPackage(string packageType, string IMEI, DateTime timestamp, byte[] data)
	{
		string savepath = Path.Combine("error_packages", IMEI + ".txt");
		AppendToFile(savepath, "[" + packageType + "][" + timestamp.ToString("yyyy-MM-dd HH:mm:ss") + "] " + BitConverter.ToString(data));
	}

	public static void WriteErrorPackage(string packageType, string IMEI, DateTime timestamp, string json)
	{
		string savepath = Path.Combine("error_packages", IMEI + "_" + DateTime.UtcNow.AddHours(7.0).ToString("yyyyMMdd") + ".txt");
		AppendToFile(savepath, "[" + packageType + "][" + timestamp.ToString("yyyy-MM-dd HH:mm:ss") + "] " + json);
	}

	public static void PrintError(string content)
	{
		Console.ForegroundColor = ConsoleColor.Red;
		Console.WriteLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
		Console.ForegroundColor = ConsoleColor.White;
	}

	public static void WriteErrorLog(string content)
	{
		DateTime now = DateTime.Now;
		string savepath = Path.Combine("logs", now.ToString("yyyy-MM-dd") + "_log.txt");
		AppendToFile(savepath, "[" + now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
	}

	public static void WriteLog(string filename, string content)
	{
		DateTime now = DateTime.Now;
		string savepath = Path.Combine("logs", filename + "_log.txt");
		AppendToFile(savepath, "[" + now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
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

	public static void WriteExcuteLog(string content)
	{
		DateTime now = DateTime.Now;
		string savepath = Path.Combine("logs", "execute_log.txt");
		AppendToFile(savepath, "[" + now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
	}

	public static void WriteHandleLog(string content)
	{
		DateTime now = DateTime.Now;
		string savepath = Path.Combine("handle-logs", now.ToString("yyyy-MM-dd") + "_log.txt");
		AppendToFile(savepath, "[" + now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
	}

	public static void WriteDevicePackage(string processor, string device_imei, string content)
	{
		if (!(device_imei == "UNKNOWN"))
		{
			DateTime gmt7Now = DateTime.UtcNow.AddHours(7.0);
			string yyyyMMdd = gmt7Now.ToString("yyyyMMdd");
			string savepath = Path.Combine("device-packages", processor, yyyyMMdd, device_imei + ".txt");
			AppendToFile(savepath, "[" + gmt7Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + content);
		}
	}
}
