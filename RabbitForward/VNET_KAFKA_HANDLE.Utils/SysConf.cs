using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace VNET_KAFKA_HANDLE.Utils;

public class SysConf
{
	public string VNET_SERVER { get; set; }

	public string KAFKA_DOMAIN { get; set; }

	public string KAFKA_USERNAME { get; set; }

	public string KAFKA_PASSWORD { get; set; }

	public string HOST { get; set; }

	public string PORT { get; set; }

	public string RABBIT_VHOST { get; set; }

	public string RABBIT_USERNAME { get; set; }

	public string RABBIT_PASSWORD { get; set; }

	public string RABBIT_QUEUE { get; set; }

	public string RABBIT_IP { get; set; }

	public string RABBIT_PORT { get; set; }

	public SysConf(string fileName)
	{
		CultureInfo info = CultureInfo.InvariantCulture;
		try
		{
			string[] s = File.ReadAllLines(fileName);
			Dictionary<string, string> parameters = new Dictionary<string, string>();
			string[] array = s;
			string[] array2 = array;
			foreach (string line in array2)
			{
				if (!string.IsNullOrEmpty(line) && line.Contains("=") && line[0] != '#')
				{
					int index = line.IndexOf('=');
					string key = line.Substring(0, index);
					string value = line.Substring(index + 1);
					parameters[key] = value;
				}
			}
			VNET_SERVER = parameters["VNET_SERVER"];
			KAFKA_DOMAIN = parameters["KAFKA_DOMAIN"];
			KAFKA_USERNAME = parameters["KAFKA_USERNAME"];
			KAFKA_PASSWORD = parameters["KAFKA_PASSWORD"];
			HOST = parameters["HOST"];
			PORT = parameters["PORT"];
			RABBIT_VHOST = parameters["RABBIT_VHOST"];
			RABBIT_USERNAME = parameters["RABBIT_USERNAME"];
			RABBIT_PASSWORD = parameters["RABBIT_PASSWORD"];
			RABBIT_QUEUE = parameters["RABBIT_QUEUE"];
			RABBIT_IP = parameters["RABBIT_IP"];
			RABBIT_PORT = parameters["RABBIT_PORT"];
			if (string.IsNullOrEmpty(VNET_SERVER))
			{
				DataPool.MAXQUEUE = 20000;
			}
			Console.WriteLine("-->  API LISTIEN ON http://" + HOST + ":" + PORT + "/");
			Console.WriteLine();
		}
		catch (Exception ex)
		{
			Console.WriteLine(ex.ToString());
			throw new Exception("critical exception. System config file notfound or error " + ex.Message);
		}
	}
}
