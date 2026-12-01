using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackServerHandler
{
	private const int LISTEN_BACKLOG = 2048;

	private const int SHUTDOWN_GRACE_MILLISECONDS = 500;

	private const int CLIENT_ID_LENGTH = 12;

	public AsyncCallback skCallBack;

	public Socket m_mainSocket;

	public Hashtable socketList = new Hashtable();

	public Dictionary<DeviceClient, ProtrackTCPProcessor> processorList = new Dictionary<DeviceClient, ProtrackTCPProcessor>();

	private readonly object listLock = new object();

	public bool shutdown;

	public bool stopping;

	private readonly Action<DeviceClient, string> disconnectAction;

	public ProtrackServerHandler(int port)
	{
		disconnectAction = delegate(DeviceClient client, string reason)
		{
			ClientDisconnect(client, force: false, reason);
		};
		skCallBack = OnDataReceived;
		m_mainSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		IPEndPoint ipLocal = new IPEndPoint(IPAddress.Any, port);
		m_mainSocket.Bind(ipLocal);
		m_mainSocket.Listen(2048);
		m_mainSocket.BeginAccept(OnClientConnect, null);
	}

	public void Stop()
	{
		if (stopping)
		{
			return;
		}
		stopping = true;
		Console.WriteLine("Protrack Server shutting down....");
		Thread.Sleep(500);
		try
		{
			DeviceClient[] array = processorList.Keys.ToArray();
			foreach (DeviceClient c in array)
			{
				try
				{
					TcpConnectionStats.Unregister(c, "server_shutdown");
					processorList[c].socket.Close();
				}
				catch (Exception e2)
				{
					Logger.exLog(null, e2.ToString());
				}
			}
			m_mainSocket.Shutdown(SocketShutdown.Both);
		}
		catch (Exception e)
		{
			Logger.exLog(null, e.ToString());
		}
		Console.WriteLine("Protrack Server stopped");
	}

	public void OnClientConnect(IAsyncResult asyn)
	{
		if (shutdown)
		{
			return;
		}
		DeviceClient acceptedClient = null;
		try
		{
			Socket workerSocket = m_mainSocket.EndAccept(asyn);
			TcpSocketOptions.ApplyKeepAlive(workerSocket);
			string clientID = Guid.NewGuid().ToString("N").Substring(0, 12);
			DeviceClient client = new DeviceClient(workerSocket, clientID);
			acceptedClient = client;
			TcpConnectionStats.Register(client, "PROTRACK_TCP", disconnectAction);
			lock (listLock)
			{
				socketList.Add(clientID, workerSocket);
				processorList.Add(client, new ProtrackTCPProcessor(workerSocket, client));
				workerSocket.BeginReceive(processorList[client].DataBuff, 0, processorList[client].DataBuff.Length, SocketFlags.None, skCallBack, processorList[client]);
			}
		}
		catch (SocketException)
		{
			if (acceptedClient != null)
			{
				ClientDisconnect(acceptedClient, force: false, "socket_error");
			}
		}
		catch (Exception e)
		{
			if (acceptedClient != null)
			{
				ClientDisconnect(acceptedClient, force: false, "processing_error");
			}
			Logger.exLog(null, e.ToString());
		}
		m_mainSocket.BeginAccept(OnClientConnect, null);
	}

	public void OnDataReceived(IAsyncResult asyn)
	{
		ProtrackTCPProcessor packet = (ProtrackTCPProcessor)asyn.AsyncState;
		try
		{
			int byteRead = packet.socket.EndReceive(asyn);
			if (byteRead > 0)
			{
				TcpConnectionStats.RecordReceived(packet.client, byteRead);
			}
			if (byteRead > 0 && packet.GatherPacket(byteRead) == 0)
			{
				if (packet.socket.Connected)
				{
					packet.socket.BeginReceive(packet.DataBuff, 0, packet.DataBuff.Length, SocketFlags.None, skCallBack, packet);
				}
				else
				{
					ClientDisconnect(packet.client, force: false, "socket_error");
				}
			}
			else
			{
				string reason = ((byteRead == 0) ? "remote_closed" : "invalid_protocol");
				ClientDisconnect(packet.client, force: false, reason);
			}
		}
		catch (ObjectDisposedException)
		{
			ClientDisconnect(packet.client, force: false, "socket_error");
		}
		catch (SocketException)
		{
			ClientDisconnect(packet.client, force: false, "socket_error");
		}
		catch (Exception ex)
		{
			Logger.exLog(packet.client, ex.ToString());
			ClientDisconnect(packet.client, force: false, "processing_error");
		}
	}

	public void ClientDisconnect(DeviceClient client, bool force = false, string disconnectReason = "other")
	{
		try
		{
			TcpConnectionStats.Unregister(client, disconnectReason);
			client.disconnect(force);
			RemoveFromOnlineClients(client);
			lock (listLock)
			{
				if (socketList.ContainsKey(client.getClientID()))
				{
					socketList.Remove(client.getClientID());
					processorList.Remove(client);
				}
			}
			client.getSocket().Close();
		}
		catch (Exception e)
		{
			Logger.exLog(client, e.ToString());
		}
	}

	private static void RemoveFromOnlineClients(DeviceClient client)
	{
		if (string.IsNullOrEmpty(client.device_imei))
		{
			return;
		}
		lock (ProtrackTCPProcessor.listTCPClient)
		{
			if (ProtrackTCPProcessor.listTCPClient.TryGetValue(client.device_imei, out DeviceClient existing) && existing == client)
			{
				ProtrackTCPProcessor.listTCPClient.Remove(client.device_imei);
			}
		}
	}
}
