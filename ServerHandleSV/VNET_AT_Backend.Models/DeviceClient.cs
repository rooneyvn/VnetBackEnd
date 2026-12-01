using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace VNET_AT_Backend.Models;

public class DeviceClient
{
	private Socket socket;

	private string clientID;

	public bool online;

	private byte disconnect_status;

	private byte pending_disconnect;

	private Queue<byte[]> sendQueue;

	private int queue_length;

	private bool sendable = true;

	private static int nb_instance;

	public string remoteIp;

	public string device_imei { get; set; }

	public DeviceClient(uint id)
	{
		socket = null;
		clientID = "";
		online = false;
		Interlocked.Increment(ref nb_instance);
	}

	public DeviceClient(Socket s, string id)
	{
		socket = s;
		clientID = id;
		online = false;
		sendQueue = new Queue<byte[]>();
		remoteIp = (s.RemoteEndPoint as IPEndPoint).Address.ToString();
		Interlocked.Increment(ref nb_instance);
	}

	~DeviceClient()
	{
		Interlocked.Decrement(ref nb_instance);
	}

	public static int getNbInstance()
	{
		return nb_instance;
	}

	public Socket getSocket()
	{
		return socket;
	}

	public string getClientID()
	{
		return clientID;
	}

	public void reply(byte[] buff)
	{
		if (disconnect_status > 0)
		{
			return;
		}
		lock (sendQueue)
		{
			if (queue_length + buff.Length > 500000)
			{
				disconnect();
				return;
			}
			sendQueue.Enqueue(buff);
			queue_length += buff.Length;
			if (sendable)
			{
				sendPacket();
			}
		}
	}

	private void sendPacket()
	{
		sendable = false;
		byte[] currentPacket = new byte[queue_length];
		int pos = 0;
		while (sendQueue.Count > 0)
		{
			byte[] p = sendQueue.Dequeue();
			Array.Copy(p, 0, currentPacket, pos, p.Length);
			pos += p.Length;
		}
		queue_length = 0;
		try
		{
			AsyncCallback skCallBack = SendDataCheck;
			if (socket != null)
			{
				socket.BeginSend(currentPacket, 0, currentPacket.Length, SocketFlags.None, skCallBack, currentPacket.Length);
			}
		}
		catch (Exception)
		{
			disconnect();
		}
	}

	public void SendDataCheck(IAsyncResult asyn)
	{
		if (disconnect_status > 0)
		{
			if (socket == null)
			{
				return;
			}
			try
			{
				if (socket.Connected)
				{
					socket.Shutdown(SocketShutdown.Both);
				}
				return;
			}
			catch (Exception)
			{
				return;
			}
			finally
			{
				socket.Close();
			}
		}
		try
		{
			int buffer_len = (int)asyn.AsyncState;
			int nb_send = socket.EndSend(asyn);
			lock (sendQueue)
			{
				if (sendQueue.Count > 0)
				{
					sendPacket();
				}
				else
				{
					sendable = true;
				}
			}
		}
		catch (Exception)
		{
			disconnect();
		}
	}

	public void disconnect(bool force = false)
	{
		if (disconnect_status == 0)
		{
			disconnect_status = 1;
			if (online)
			{
				online = false;
			}
		}
	}
}
