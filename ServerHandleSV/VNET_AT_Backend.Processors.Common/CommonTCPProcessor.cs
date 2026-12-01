using System;
using System.Net.Sockets;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Processors.Concox7878.EV04;
using VNET_AT_Backend.Processors.VNETGPS.TG102;

namespace VNET_AT_Backend.Processors.Common;

public class CommonTCPProcessor
{
	public byte[] DataBuff = new byte[2048];

	public Socket socket;

	public DeviceClient client;

	private EV04TCPProcessor? _ev04;

	private TG102TCPProcessor? _tg102;

	private bool _detected { get; set; }

	public CommonTCPProcessor(Socket s, DeviceClient c)
	{
		socket = s;
		client = c;
	}

	public int GatherPacket(int nbByte)
	{
		if (!_detected)
		{
			if (nbByte == 0)
			{
				return 1;
			}
			byte firstByte = DataBuff[0];
			switch (firstByte)
			{
			case 120:
			case 121:
				_ev04 = new EV04TCPProcessor(socket, client);
				TcpConnectionStats.SetProcessor(client, "EV04_TCP_COMMON");
				_detected = true;
				break;
			case 36:
				_tg102 = new TG102TCPProcessor(socket, client);
				TcpConnectionStats.SetProcessor(client, "TG102_TCP_COMMON");
				_detected = true;
				break;
			default:
				Logger.PrintError($"Unknown protocol (first byte 0x{firstByte:X2}) from {client.getClientID()}, disconnecting");
				return 1;
			}
		}
		if (_ev04 != null)
		{
			return ForwardInChunks(nbByte, _ev04.DataBuff, (int n) => _ev04.GatherPacket(n, isDirect: false));
		}
		if (_tg102 != null)
		{
			return ForwardInChunks(nbByte, _tg102.DataBuff, (int n) => _tg102.gatherPacket(n, isDirect: false));
		}
		return 1;
	}

	/// <summary>
	/// Chuyển dữ liệu vừa nhận sang buffer của processor con theo từng khúc vừa kích thước buffer đó
	/// (TG102 chỉ có 1024B, buffer common 2048B). Processor con giữ trạng thái ghép frame giữa các khúc.
	/// </summary>
	private int ForwardInChunks(int nbByte, byte[] targetBuff, Func<int, int> gather)
	{
		int offset = 0;
		while (offset < nbByte)
		{
			int chunk = Math.Min(targetBuff.Length, nbByte - offset);
			Array.Copy(DataBuff, offset, targetBuff, 0, chunk);
			int result = gather(chunk);
			if (result != 0)
			{
				return result;
			}
			offset += chunk;
		}
		return 0;
	}
}
