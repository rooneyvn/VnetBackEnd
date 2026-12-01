using System;
using System.IO;

namespace VNET_KAFKA_HANDLE.Utils;

public class MyLogger
{
	public static void onlySaveLog(string log)
	{
		DateTime now = DateTime.Now;
		File.AppendAllText("logs/" + now.ToString("yyyy-MM-dd") + "-log.txt", "[" + now.ToString("dd/MM/yyyy HH:mm:ss") + "]: " + log + "\r\n");
	}

	public static void saveLog(string log)
	{
		DateTime now = DateTime.Now;
		Console.WriteLine("[" + now.ToString("dd/MM/yyyy HH:mm:ss") + "] " + log);
		File.AppendAllText("logs/" + now.ToString("yyyy-MM-dd") + "-log.txt", "[" + now.ToString("dd/MM/yyyy HH:mm:ss") + "]: " + log + "\r\n");
	}

	public static void writeLine(string log)
	{
		Console.WriteLine("[" + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + "] " + log);
	}
}
