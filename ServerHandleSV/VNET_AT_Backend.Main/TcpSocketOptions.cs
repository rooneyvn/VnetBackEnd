using System;
using System.Net.Sockets;
using System.Threading;

namespace VNET_AT_Backend.Main;

public static class TcpSocketOptions
{
	public const int KEEPALIVE_TIME_SECONDS = 300;

	public const int KEEPALIVE_INTERVAL_SECONDS = 60;

	public const int KEEPALIVE_RETRY_COUNT = 5;

	private static int _keepAliveErrorLogged;

	public static void ApplyKeepAlive(Socket socket)
	{
		try
		{
			socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, optionValue: true);
			socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TypeOfService, 300);
			socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.BlockSource, 60);
			socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.DontRoute, 5);
		}
		catch (Exception e)
		{
			if (Interlocked.Exchange(ref _keepAliveErrorLogged, 1) == 0)
			{
				Logger.PrintError("TcpSocketOptions.ApplyKeepAlive not fully supported: " + e.Message);
			}
		}
	}
}
