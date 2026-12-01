using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Timers;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using VNET_KAFKA_HANDLE.Utils;

namespace VNET_KAFKA_HANDLE;

public class RabbitConnect
{
	private static int MAX_QUEUE = 1000;

	private IConnection _connection;

	private IChannel _channel;

	private bool connecting;

	private string url;

	private Timer timer = new Timer(1000.0);

	private Queue<string> msgQueue = new Queue<string>();

	private AsyncEventingBasicConsumer consumer;

	public RabbitConnect()
	{
		if (!string.IsNullOrEmpty(Program.sysConfig.VNET_SERVER))
		{
			url = Program.sysConfig.VNET_SERVER + "/v1/handle/rabbit";
			timer.Elapsed += delegate
			{
				PushMessage();
			};
			timer.Start();
		}
	}

	public async void createConsumer(string queueName)
	{
		consumer = new AsyncEventingBasicConsumer(_channel);
		consumer.ReceivedAsync += async delegate(object sender, BasicDeliverEventArgs ea)
		{
			byte[] body = ea.Body.ToArray();
			string message = Encoding.UTF8.GetString(body);
			lock (msgQueue)
			{
				msgQueue.Enqueue(message);
			}
			if (msgQueue.Count % (MAX_QUEUE / 10) == 0)
			{
				MyLogger.writeLine("RabbitMQ Queuing, Queue size: " + msgQueue.Count);
			}
			await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
			if (msgQueue.Count > MAX_QUEUE * 10)
			{
				await _channel.BasicCancelAsync(ea.ConsumerTag);
			}
		};
		await _channel.BasicConsumeAsync(queueName, autoAck: false, consumer);
	}

	public async void Connect()
	{
		connecting = true;
		SysConf sysconf = Program.sysConfig;
		ConnectionFactory factory = new ConnectionFactory();
		factory.HostName = sysconf.RABBIT_IP;
		factory.Port = int.Parse(sysconf.RABBIT_PORT);
		factory.VirtualHost = sysconf.RABBIT_VHOST;
		factory.UserName = sysconf.RABBIT_USERNAME;
		factory.Password = sysconf.RABBIT_PASSWORD;
		try
		{
			_connection = await factory.CreateConnectionAsync();
			_channel = await _connection.CreateChannelAsync();
			Console.WriteLine("RabbitMQ connected");
			createConsumer(sysconf.RABBIT_QUEUE);
		}
		catch (Exception ex)
		{
			MyLogger.writeLine("RabbitMQ Connect() throw error message: " + ex.ToString());
		}
		connecting = false;
	}

	public void PushMessage()
	{
		if (!_connection.IsOpen)
		{
			if (!connecting)
			{
				Connect();
			}
		}
		else if (!consumer.IsRunning && msgQueue.Count < MAX_QUEUE)
		{
			createConsumer(Program.sysConfig.RABBIT_QUEUE);
		}
		if (msgQueue.Count <= 0)
		{
			return;
		}
		List<string> msgToSend = new List<string>();
		while (msgQueue.Count > 0 && msgToSend.Count < MAX_QUEUE)
		{
			lock (msgQueue)
			{
				msgToSend.Add(msgQueue.Dequeue());
			}
			if (msgQueue.Count % (MAX_QUEUE / 10) == 0)
			{
				MyLogger.writeLine("RabbitMQ Dequeuing, Queue size: " + msgQueue.Count);
			}
		}
		if (msgToSend.Count <= 0)
		{
			return;
		}
		using HttpClient client = new HttpClient();
		try
		{
			int count = msgToSend.Count;
			StringContent content = new StringContent(JsonConvert.SerializeObject(msgToSend), Encoding.UTF8, "application/json");
			HttpResponseMessage response = client.PostAsync(new Uri(url), content).Result;
			if (!response.IsSuccessStatusCode)
			{
				MyLogger.writeLine("PushRBMessage() throw status code: " + response.StatusCode);
			}
			else
			{
				MyLogger.writeLine("Pushed " + count + " messages");
			}
		}
		catch (Exception ex)
		{
			MyLogger.writeLine("PushRBMessage() throw error message: " + ex.Message);
		}
	}
}
