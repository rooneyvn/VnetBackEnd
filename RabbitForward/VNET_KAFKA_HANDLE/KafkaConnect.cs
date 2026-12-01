using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using Confluent.Kafka;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using VNET_KAFKA_HANDLE.Utils;

namespace VNET_KAFKA_HANDLE;

public class KafkaConnect
{
	private string token = "";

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

	private void StartKafkaEventThread(string topicType, string topicName)
	{
		if (topicName == string.Empty)
		{
			return;
		}
		Thread thread = new Thread((ThreadStart)delegate
		{
			ConsumerConfig config = new ConsumerConfig
			{
				GroupId = "group-vnet-gps",
				BootstrapServers = address,
				AutoOffsetReset = AutoOffsetReset.Earliest
			};
			using IConsumer<Ignore, string> consumer = new ConsumerBuilder<Ignore, string>(config).Build();
			consumer.Subscribe(topicName);
			try
			{
				ConsumeResult<Ignore, string> consumeResult = consumer.Consume(60000);
				while (!cts.IsCancellationRequested)
				{
					try
					{
						if (consumeResult == null || !DataPool.PushDataToQueue(topicType, consumeResult.Message.Value))
						{
							Thread.Sleep(1000);
						}
						else
						{
							consumeResult = null;
						}
						if (consumeResult == null)
						{
							consumeResult = consumer.Consume(60000);
						}
					}
					catch (ConsumeException ex)
					{
						Console.WriteLine("Error occured: " + ex.Error.Reason);
					}
				}
			}
			catch (Exception)
			{
				consumer.Close();
			}
		});
		thread.Start();
	}

	public bool GetTokenFromServer()
	{
		string baseUrl = Program.sysConfig.KAFKA_DOMAIN + "/api/v1/basic/key?username={0}&password={1}";
		string url = string.Format(baseUrl, Program.sysConfig.KAFKA_USERNAME, Program.sysConfig.KAFKA_PASSWORD);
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
		MyLogger.writeLine("Can not Get new Kafka Token from server ");
		return false;
	}

	public bool GetKafkaTopic()
	{
		try
		{
			string url = Program.sysConfig.KAFKA_DOMAIN + "/api/v1/basic/message/queue/info";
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
						Uri myUri = new Uri(Program.sysConfig.KAFKA_DOMAIN);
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
				Console.WriteLine(" state: " + stateTopicName);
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
				Console.WriteLine(" card: " + cardTopicName);
			}
			return true;
		}
		catch (Exception ex)
		{
			MyLogger.writeLine("Get KafkaTopic error: " + ex.ToString());
			return false;
		}
	}
}
