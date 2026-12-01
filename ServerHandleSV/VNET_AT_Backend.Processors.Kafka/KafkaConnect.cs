using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using Confluent.Kafka;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaConnect
{
	private string token = "";

	private string domain = "http://172.23.15.6:20710";

	private string user = "vnetgps";

	private string pass = "vnet@88886666";

	private CancellationTokenSource cts = new CancellationTokenSource();

	public string address { get; set; } = string.Empty;


	public string gpsTopicName { get; set; } = string.Empty;


	public string accTopicName { get; set; } = string.Empty;


	public string alarmTopicName { get; set; } = string.Empty;


	public string cardTopicName { get; set; } = string.Empty;


	public string stateTopicName { get; set; } = string.Empty;


	public string mileageTopicName { get; set; } = string.Empty;


	public string passengerTopicName { get; set; } = string.Empty;


	public string drivingStatusTopicName { get; set; } = string.Empty;


	public void startConnection()
	{
		GetTokenFromServer();
		if (!string.IsNullOrEmpty(token) && GetKafkaTopic())
		{
			StartKafkaEventThread("sub_gps", gpsTopicName);
			StartKafkaEventThread("sub_card", cardTopicName);
			StartKafkaEventThread("sub_state", stateTopicName);
		}
	}

	private void StartKafkaEventThread(string type, string topicName)
	{
		string topicName2 = topicName;
		string type2 = type;
		Thread thread = new Thread((ThreadStart)delegate
		{
			ConsumerConfig config = new ConsumerConfig
			{
				GroupId = "vnet-gps-group",
				BootstrapServers = address,
				AutoOffsetReset = AutoOffsetReset.Earliest
			};
			using IConsumer<Ignore, string> consumer = new ConsumerBuilder<Ignore, string>(config).Build();
			consumer.Subscribe(topicName2);
			try
			{
				while (!cts.IsCancellationRequested)
				{
					try
					{
						ConsumeResult<Ignore, string> consumeResult = consumer.Consume(cts.Token);
						Console.WriteLine(DateTime.Now.ToString() + "  --  " + $"Consumed message '{consumeResult.Message}' at: '{consumeResult.TopicPartitionOffset}'.");
						List<string> messages = new List<string> { consumeResult.Message.Value };
						KafkaProcessor.ProcessPackage(type2, messages);
					}
					catch (ConsumeException ex)
					{
						Console.WriteLine("Error occured: " + ex.Error.Reason);
					}
				}
			}
			catch (OperationCanceledException)
			{
				consumer.Close();
			}
		});
		thread.Start();
	}

	public bool GetTokenFromServer()
	{
		string baseUrl = domain + "/api/v1/basic/key?username={0}&password={1}";
		string url = string.Format(baseUrl, user, pass);
		HttpClient client = new HttpClient();
		HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
		Console.WriteLine("getting token....");
		HttpResponseMessage response = client.SendAsync(req).Result;
		if (response.IsSuccessStatusCode)
		{
			JObject keyvalue = ((JObject)JsonConvert.DeserializeObject(response.Content.ReadAsStringAsync().Result))?.Value<JObject>("data");
			if (keyvalue != null)
			{
				token = keyvalue?.Value<string>("key");
				Console.WriteLine("Token: " + token);
				return true;
			}
		}
		Logger.exLog(null, "Can not Get new Kafka Token from server ");
		return false;
	}

	public bool GetKafkaTopic()
	{
		try
		{
			string url = domain + "/api/v1/basic/message/queue/info";
			string bodyGPS = "{\"key\":\"" + token + "\", \"topicType\":1}";
			string bodyAlarm = "{\"key\":\"" + token + "\", \"topicType\":2}";
			string bodyMileage = "{\"key\":\"" + token + "\", \"topicType\":3}";
			string bodyAcc = "{\"key\":\"" + token + "\", \"topicType\":4}";
			string bodyState = "{\"key\":\"" + token + "\", \"topicType\":5}";
			string bodyPassenger = "{\"key\":\"" + token + "\", \"topicType\":6}";
			string bodyCard = "{\"key\":\"" + token + "\", \"topicType\":7}";
			string bodyDrivingStatus = "{\"key\":\"" + token + "\", \"topicType\":8}";
			HttpClient client = new HttpClient();
			HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, url);
			req.Content = new StringContent(bodyGPS, Encoding.UTF8, "application/json");
			Console.WriteLine("getting topics....");
			HttpResponseMessage response = client.SendAsync(req).Result;
			if (response.IsSuccessStatusCode)
			{
				JObject obj3 = (JObject)JsonConvert.DeserializeObject(response.Content.ReadAsStringAsync().Result);
				JObject topic3 = obj3.Value<JObject>("data");
				if (topic3 != null)
				{
					string addr = topic3.Value<string>("address");
					int topicType = topic3.Value<int>("topicType");
					string topicName = topic3.Value<string>("topicName");
					if (addr.Contains("127.0.0.1"))
					{
						Uri myUri = new Uri(domain);
						addr = addr.Replace("127.0.0.1", myUri.Host);
						addr = addr.Replace(":19092", ":19093");
					}
					address = addr;
					gpsTopicName = topicName;
					Console.WriteLine("Addr: " + address + " gps: " + gpsTopicName);
				}
			}
			req = new HttpRequestMessage(HttpMethod.Post, url);
			req.Content = new StringContent(bodyState, Encoding.UTF8, "application/json");
			response = client.SendAsync(req).Result;
			if (response.IsSuccessStatusCode)
			{
				JObject obj2 = (JObject)JsonConvert.DeserializeObject(response.Content.ReadAsStringAsync().Result);
				JObject topic2 = obj2.Value<JObject>("data");
				if (topic2 != null)
				{
					stateTopicName = topic2.Value<string>("topicName");
				}
			}
			req = new HttpRequestMessage(HttpMethod.Post, url);
			req.Content = new StringContent(bodyCard, Encoding.UTF8, "application/json");
			response = client.SendAsync(req).Result;
			if (response.IsSuccessStatusCode)
			{
				JObject obj = (JObject)JsonConvert.DeserializeObject(response.Content.ReadAsStringAsync().Result);
				JObject topic = obj.Value<JObject>("data");
				if (topic != null)
				{
					cardTopicName = topic.Value<string>("topicName");
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			Logger.exLog(null, "Get KafkaTopic error: " + ex.ToString());
			return false;
		}
	}
}
