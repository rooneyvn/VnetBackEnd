using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TG102ServerHandler
{
	public AsyncCallback skCallBack;

	public Socket m_mainSocket;

	public Hashtable socketList = new Hashtable();

	public Dictionary<DeviceClient, TG102TCPProcessor> processorList = new Dictionary<DeviceClient, TG102TCPProcessor>();

	private object listLock = new object();

	public int m_clientCount;

	public bool shutdown;

	public bool stopping;

	private readonly Action<DeviceClient, string> disconnectAction;

	public TG102ServerHandler(int port)
	{
		disconnectAction = delegate(DeviceClient client, string reason)
		{
			clientDisconnect(client, force: false, reason);
		};
		m_mainSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		IPEndPoint ipLocal = new IPEndPoint(IPAddress.Any, port);
		m_mainSocket.Bind(ipLocal);
		m_mainSocket.Listen(2048);
		m_mainSocket.BeginAccept(OnClientConnect, null);
	}

	public void Stop(bool save = true)
	{
		if (stopping)
		{
			return;
		}
		stopping = true;
		Console.WriteLine("Shutting down server....");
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
		Console.WriteLine("All done");
		Console.ReadLine();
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
			skCallBack = OnDataReceived;
			string clientID = Guid.NewGuid().ToString("N").Substring(0, 12);
			DeviceClient client = new DeviceClient(workerSocket, clientID);
			acceptedClient = client;
			TcpConnectionStats.Register(client, "TG102_TCP", disconnectAction);
			lock (listLock)
			{
				socketList.Add(clientID, workerSocket);
				processorList.Add(client, new TG102TCPProcessor(workerSocket, client));
				workerSocket.BeginReceive(processorList[client].DataBuff, 0, processorList[client].DataBuff.Length, SocketFlags.None, skCallBack, processorList[client]);
			}
		}
		catch (SocketException)
		{
			if (acceptedClient != null)
			{
				clientDisconnect(acceptedClient, force: false, "socket_error");
			}
		}
		catch (Exception e)
		{
			if (acceptedClient != null)
			{
				clientDisconnect(acceptedClient, force: false, "processing_error");
			}
			Logger.exLog(null, e.ToString());
		}
		m_mainSocket.BeginAccept(OnClientConnect, null);
	}

	public void OnDataReceived(IAsyncResult asyn)
	{
		TG102TCPProcessor packet = (TG102TCPProcessor)asyn.AsyncState;
		try
		{
			int byteRead = packet.socket.EndReceive(asyn);
			if (byteRead > 0)
			{
				TcpConnectionStats.RecordReceived(packet.client, byteRead);
			}
			if (byteRead > 0 && packet.gatherPacket(byteRead) == 0)
			{
				if (packet.socket.Connected)
				{
					packet.socket.BeginReceive(packet.DataBuff, 0, packet.DataBuff.Length, SocketFlags.None, skCallBack, packet);
				}
				else
				{
					clientDisconnect(packet.client, force: false, "socket_error");
				}
			}
			else
			{
				string reason = ((byteRead == 0) ? "remote_closed" : "invalid_protocol");
				clientDisconnect(packet.client, force: false, reason);
			}
		}
		catch (ObjectDisposedException)
		{
			clientDisconnect(packet.client, force: false, "socket_error");
		}
		catch (SocketException)
		{
			clientDisconnect(packet.client, force: false, "socket_error");
		}
		catch (Exception ex)
		{
			string message = "Exception type " + ex.GetType()?.ToString() + Environment.NewLine + "Exception message: " + ex.Message + Environment.NewLine + "Stack trace: " + ex.StackTrace + Environment.NewLine;
			if (ex.InnerException != null)
			{
				message = message + "---BEGIN InnerException--- " + Environment.NewLine + "Exception type " + ex.InnerException.GetType()?.ToString() + Environment.NewLine + "Exception message: " + ex.InnerException.Message + Environment.NewLine + "Stack trace: " + ex.InnerException.StackTrace + Environment.NewLine + "---END Inner Exception";
			}
			Logger.exLog(packet.client, message);
			clientDisconnect(packet.client, force: false, "processing_error");
		}
	}

	public void clientDisconnect(DeviceClient client, bool force = false, string disconnectReason = "other")
	{
		try
		{
			TcpConnectionStats.Unregister(client, disconnectReason);
			client.disconnect(force);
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
}
