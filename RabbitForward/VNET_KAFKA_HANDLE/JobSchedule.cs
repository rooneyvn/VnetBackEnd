using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using VNET_KAFKA_HANDLE.Utils;

namespace VNET_KAFKA_HANDLE;

public class JobSchedule
{
	public static DateTime? lastPushError = null;

	public static Dictionary<string, Task> taskList = new Dictionary<string, Task>();

	public static void Init()
	{
		taskList.Add("push-message", new Task(PushMessage));
		taskList.Add("repush-message", new Task(PushMessage));
	}

	public static void RunTask(string taskname)
	{
		DateTime now = DateTime.Now;
		if (!(taskname == "push-message"))
		{
			if (taskname == "repush-message" && now.Second == 5)
			{
				taskList[taskname] = Task.Run((Action)RePushMessage);
			}
		}
		else
		{
			taskList[taskname] = Task.Run((Action)PushMessage);
		}
	}

	public static void PushMessage()
	{
		List<KafkaMessageModel> messages = DataPool.TakePakageForTransfer();
		Dictionary<string, List<string>> error_messages = new Dictionary<string, List<string>>();
		if (string.IsNullOrEmpty(Program.sysConfig.VNET_SERVER))
		{
			return;
		}
		using HttpClient client = new HttpClient();
		bool have_error = false;
		Dictionary<string, List<string>> kafkaData = (from x in messages
			group x by x.topicType).ToDictionary((IGrouping<string, KafkaMessageModel> x) => x.Key, (IGrouping<string, KafkaMessageModel> x) => x.Select((KafkaMessageModel x) => x.message).ToList());
		foreach (KeyValuePair<string, List<string>> kv in kafkaData)
		{
			try
			{
				string url = Program.sysConfig.VNET_SERVER + "/v1/handle/kafka?topic=" + kv.Key;
				StringContent content = new StringContent(JsonConvert.SerializeObject(kv.Value), Encoding.UTF8, "application/json");
				HttpResponseMessage response = client.PostAsync(new Uri(url), content).Result;
			}
			catch (Exception ex)
			{
				MyLogger.writeLine("PushMessage() throw error message: " + ex.Message);
				have_error = true;
			}
			if (have_error)
			{
				if (!error_messages.ContainsKey(kv.Key))
				{
					error_messages.Add(kv.Key, kv.Value);
				}
				else
				{
					error_messages[kv.Key].AddRange(kv.Value);
				}
			}
		}
		if (error_messages.Count > 0)
		{
			lastPushError = DateTime.Now;
			List<string> lines = error_messages.Select((KeyValuePair<string, List<string>> a) => JsonConvert.SerializeObject(a)).ToList();
			string savepath = Path.Combine("error_messages", DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt");
			File.WriteAllLines(savepath, lines);
		}
		if (messages.Count > 0)
		{
			MyLogger.writeLine("Pushed " + (messages.Count - error_messages.Count) + "/" + messages.Count + " message");
		}
	}

	public static void RePushMessage()
	{
		DateTime now = DateTime.Now;
		if (lastPushError.HasValue && now.AddMinutes(-5.0) < lastPushError.Value)
		{
			return;
		}
		DateTime startDate = DateTime.Now.Date;
		DateTime endDate = startDate.AddDays(-5.0);
		List<string> filepaths = Directory.GetFiles("error_messages").ToList();
		DateTime yyyyMMdd = startDate;
		while (yyyyMMdd > endDate)
		{
			string dtstring = yyyyMMdd.ToString("yyyyMMdd");
			for (int i = 0; i < filepaths.Count; i++)
			{
				string filepath = filepaths[i];
				if (!filepath.Contains(dtstring))
				{
					continue;
				}
				Dictionary<string, List<string>> error_messages = new Dictionary<string, List<string>>();
				string[] lines = File.ReadAllLines(filepath);
				using (HttpClient client = new HttpClient())
				{
					bool have_error = false;
					List<Dictionary<string, List<string>>> kafka = lines.Select((string x) => string.IsNullOrEmpty(x) ? null : JsonConvert.DeserializeObject<Dictionary<string, List<string>>>(x)).ToList();
					foreach (Dictionary<string, List<string>> j in kafka)
					{
						if (j == null)
						{
							continue;
						}
						foreach (string kv in j.Keys)
						{
							try
							{
								string url = Program.sysConfig.VNET_SERVER + "/v1/handle/kafka?topic=" + kv;
								StringContent content = new StringContent(JsonConvert.SerializeObject(j[kv]), Encoding.UTF8, "application/json");
								HttpResponseMessage response = client.PostAsync(new Uri(url), content).Result;
							}
							catch (Exception ex)
							{
								MyLogger.writeLine("RePushMessage() throw error message: " + ex.Message);
								have_error = true;
							}
							if (!error_messages.ContainsKey(kv))
							{
								error_messages.Add(kv, j[kv]);
							}
							else
							{
								error_messages[kv].AddRange(j[kv]);
							}
						}
					}
				}
				MyLogger.writeLine("Repushed filepath `" + filepath + "` done with " + (lines.Length - error_messages.Count) + "/" + lines.Length + " message");
				File.Delete(filepath);
				if (error_messages.Count != 0)
				{
					List<string> error_lines = error_messages.Select((KeyValuePair<string, List<string>> a) => JsonConvert.SerializeObject(a)).ToList();
					File.WriteAllLines(filepath, error_lines);
					lastPushError = DateTime.Now;
					break;
				}
			}
			yyyyMMdd = yyyyMMdd.AddDays(-1.0);
		}
	}
}
