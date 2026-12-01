using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Processors.VNETGPS.TG102;

namespace VNET_AT_Backend.Handlers;

public class HandleMQTT
{
	public static IMqttClient mqttClient;

	public bool connected;

	public static string url = "white.aithings.vn:18833";

	public static string clientID = "backendVnet01";

	public static List<string> subDeviceList = new List<string>();

	public HandleMQTT()
	{
		subscribe();
	}

	private Task handleMsg(MqttApplicationMessageReceivedEventArgs e)
	{
		try
		{
			string str = e.ApplicationMessage.ConvertPayloadToString();
			Console.WriteLine("mqtt recv: " + str);
			string[] strdata = str.Split(':');
			if (strdata[0] == "c")
			{
				if (TG102TCPProcessor.listTCPClient.ContainsKey(strdata[1]))
				{
					DeviceClient client = TG102TCPProcessor.listTCPClient[strdata[1]];
					client.reply(Encoding.ASCII.GetBytes(strdata[2]));
				}
			}
			else if (strdata[0] == "s")
			{
				if (!subDeviceList.Contains(strdata[1]))
				{
					subDeviceList.Add(strdata[1]);
					sendDeviceData("backend", "Subscribing to " + strdata[1]);
				}
				else
				{
					subDeviceList.Remove(strdata[1]);
					sendDeviceData("backend", "Unsub to " + strdata[1]);
				}
			}
			else if (strdata[0] == "r")
			{
				subDeviceList.Clear();
				sendDeviceData("backend", "Sub list cleared");
			}
		}
		catch (Exception ex)
		{
			Logger.exLog(null, ex.ToString());
		}
		return Task.CompletedTask;
	}

	private Task handleDisconnected(MqttClientDisconnectedEventArgs e)
	{
		Console.WriteLine("MQTT disconnected");
		connected = false;
		return Task.CompletedTask;
	}

	public async void subscribe()
	{
		_ = 1;
		try
		{
			MqttFactory mqttFactory = new MqttFactory();
			mqttClient = mqttFactory.CreateMqttClient();
			string[] mqtturl = url.Split(':');
			MqttClientOptions mqttClientOptions = new MqttClientOptionsBuilder().WithTcpServer(mqtturl[0], int.Parse(mqtturl[1])).WithClientId(clientID).WithCleanSession(value: false)
				.WithCredentials(clientID, "6731e9150e8089ae")
				.Build();
			mqttClient.ApplicationMessageReceivedAsync += handleMsg;
			mqttClient.DisconnectedAsync += handleDisconnected;
			if ((await mqttClient.ConnectAsync(mqttClientOptions, CancellationToken.None)).ResultCode == MqttClientConnectResultCode.Success)
			{
				await mqttClient.SubscribeAsync("vnet/control", MqttQualityOfServiceLevel.AtMostOnce, CancellationToken.None);
				Console.WriteLine(url);
				Console.WriteLine("MQTT subscription ok");
				connected = true;
			}
		}
		catch (Exception ex)
		{
			Logger.exLog(null, ex.ToString());
		}
	}

	public static void sendDeviceData(string device_id, string data)
	{
		if (!Program.mqtt_disable)
		{
			mqttClient.PublishStringAsync("vnet/data", device_id + ":" + data);
		}
	}
}
