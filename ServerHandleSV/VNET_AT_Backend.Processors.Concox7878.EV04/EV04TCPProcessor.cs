using System;
using System.Collections.Generic;
using System.Net.Sockets;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Processors.Concox7878.EV04;

public class EV04TCPProcessor
{
	public const byte START_BIT_SHORT = 120;

	public const byte START_BIT_LONG = 121;

	public const byte STOP_BIT_1 = 13;

	public const byte STOP_BIT_2 = 10;

	public const byte PROTOCOL_LOGIN = 1;

	public const byte PROTOCOL_HEARTBEAT = 19;

	public const byte PROTOCOL_LOCATION = 34;

	public const byte PROTOCOL_ALARM = 38;

	public const byte PROTOCOL_COMMAND = 128;

	public const byte PROTOCOL_LOCATION_EXTRA = 49;

	public const byte PROTOCOL_USER = 148;

	public static Dictionary<string, DeviceClient> listTCPClient = new Dictionary<string, DeviceClient>();

	public Socket socket;

	public DeviceClient client;

	public byte[] DataBuff = new byte[2048];

	private int nextPos;

	private int packetLen;

	private byte[] currentPacket = Array.Empty<byte>();

	private bool isLongPacket;

	private static readonly ushort[] CrcTable = new ushort[256]
	{
		0, 4489, 8978, 12955, 17956, 22445, 25910, 29887, 35912, 40385,
		44890, 48851, 51820, 56293, 59774, 63735, 4225, 264, 13203, 8730,
		22181, 18220, 30135, 25662, 40137, 36160, 49115, 44626, 56045, 52068,
		63999, 59510, 8450, 12427, 528, 5017, 26406, 30383, 17460, 21949,
		44362, 48323, 36440, 40913, 60270, 64231, 51324, 55797, 12675, 8202,
		4753, 792, 30631, 26158, 21685, 17724, 48587, 44098, 40665, 36688,
		64495, 60006, 55549, 51572, 16900, 21389, 24854, 28831, 1056, 5545,
		10034, 14011, 52812, 57285, 60766, 64727, 34920, 39393, 43898, 47859,
		21125, 17164, 29079, 24606, 5281, 1320, 14259, 9786, 57037, 53060,
		64991, 60502, 39145, 35168, 48123, 43634, 25350, 29327, 16404, 20893,
		9506, 13483, 1584, 6073, 61262, 65223, 52316, 56789, 43370, 47331,
		35448, 39921, 29575, 25102, 20629, 16668, 13731, 9258, 5809, 1848,
		65487, 60998, 56541, 52564, 47595, 43106, 39673, 35696, 33800, 38273,
		42778, 46739, 49708, 54181, 57662, 61623, 2112, 6601, 11090, 15067,
		20068, 24557, 28022, 31999, 38025, 34048, 47003, 42514, 53933, 49956,
		61887, 57398, 6337, 2376, 15315, 10842, 24293, 20332, 32247, 27774,
		42250, 46211, 34328, 38801, 58158, 62119, 49212, 53685, 10562, 14539,
		2640, 7129, 28518, 32495, 19572, 24061, 46475, 41986, 38553, 34576,
		62383, 57894, 53437, 49460, 14787, 10314, 6865, 2904, 32743, 28270,
		23797, 19836, 50700, 55173, 58654, 62615, 32808, 37281, 41786, 45747,
		19012, 23501, 26966, 30943, 3168, 7657, 12146, 16123, 54925, 50948,
		62879, 58390, 37033, 33056, 46011, 41522, 23237, 19276, 31191, 26718,
		7393, 3432, 16371, 11898, 59150, 63111, 50204, 54677, 41258, 45219,
		33336, 37809, 27462, 31439, 18516, 23005, 11618, 15595, 3696, 8185,
		63375, 58886, 54429, 50452, 45483, 40994, 37561, 33584, 31687, 27214,
		22741, 18780, 15843, 11370, 7921, 3960
	};

	public EV04TCPProcessor(Socket s, DeviceClient c)
	{
		socket = s;
		client = c;
	}

	public int GatherPacket(int nbByte, bool isDirect = true)
	{
		int i = 0;
		while (i < nbByte)
		{
			switch (nextPos)
			{
			case 0:
				if (DataBuff[i] == 120)
				{
					isLongPacket = false;
					nextPos++;
				}
				else if (DataBuff[i] == 121)
				{
					isLongPacket = true;
					nextPos++;
				}
				i++;
				continue;
			case 1:
			{
				byte expectedStartBit = (byte)(isLongPacket ? 121 : 120);
				if (DataBuff[i] != expectedStartBit)
				{
					nextPos = 0;
					i++;
				}
				else
				{
					nextPos++;
					i++;
				}
				continue;
			}
			case 2:
			{
				if (isLongPacket)
				{
					packetLen = DataBuff[i] << 8;
					nextPos++;
					i++;
					continue;
				}
				packetLen = DataBuff[i];
				int fullPacketLen = packetLen + 5;
				currentPacket = new byte[fullPacketLen];
				currentPacket[0] = 120;
				currentPacket[1] = 120;
				currentPacket[2] = DataBuff[i];
				nextPos++;
				i++;
				continue;
			}
			case 3:
				if (isLongPacket)
				{
					packetLen += DataBuff[i];
					int fullPacketLen2 = packetLen + 6;
					currentPacket = new byte[fullPacketLen2];
					currentPacket[0] = 121;
					currentPacket[1] = 121;
					currentPacket[2] = (byte)(packetLen >> 8);
					currentPacket[3] = DataBuff[i];
					nextPos++;
					i++;
					continue;
				}
				break;
			}
			int headerLen = (isLongPacket ? 4 : 3);
			int expectedTotal = (isLongPacket ? (packetLen + 6) : (packetLen + 5));
			int currentDataPos = nextPos - (isLongPacket ? 4 : 3) + headerLen;
			int bytesToCopy = Math.Min(expectedTotal - currentDataPos, nbByte - i);
			if (currentDataPos + bytesToCopy <= currentPacket.Length)
			{
				Array.Copy(DataBuff, i, currentPacket, currentDataPos, bytesToCopy);
			}
			nextPos += bytesToCopy;
			i += bytesToCopy;
			int expectedLen = (isLongPacket ? (packetLen + 4) : (packetLen + 3));
			if (nextPos >= expectedLen)
			{
				try
				{
					ProcessPacket(currentPacket, isDirect);
				}
				catch (Exception ex)
				{
					Logger.exLog(client, ex.ToString());
				}
				nextPos = 0;
				packetLen = 0;
			}
		}
		return 0;
	}

	public (byte protocolNo, ushort serialNumber, bool isLongPacket, bool parseSuccess) GetPacketInfo(byte[] packet)
	{
		bool isLong = packet[0] == 121;
		int protocolIndex = (isLong ? 4 : 3);
		if (packet.Length <= protocolIndex)
		{
			return (0, 0, isLong, false);
		}
		byte protocolNo = packet[protocolIndex];
		int serialNumberIndex = packet.Length - 6;
		ushort serialNumber = 0;
		if (serialNumberIndex > protocolIndex && serialNumberIndex + 1 < packet.Length)
		{
			serialNumber = (ushort)((packet[serialNumberIndex] << 8) | packet[serialNumberIndex + 1]);
		}
		return (protocolNo, serialNumber, isLong, true);
	}

	private void ProcessPacket(byte[] packet, bool isDirect)
	{
		if (packet.Length < 5)
		{
			return;
		}
		string strHex = BitConverter.ToString(packet).Replace("-", "");
		(byte protocolNo, ushort serialNumber, bool isLongPacket, bool parseSuccess) packetInfo = GetPacketInfo(packet);
		var (protocolNo, serialNumber, isLong, _) = packetInfo;
		if (!packetInfo.parseSuccess)
		{
			Logger.PrintError("[EV04] Failed to parse packet from IP " + client.remoteIp + ", raw: " + strHex);
			return;
		}
		string processor_model = (isDirect ? "EV04_TCP" : "EV04_TCP_COMMON");
		switch (protocolNo)
		{
		case 1:
			HandleLogin(packet, strHex, protocolNo, serialNumber, isLong);
			return;
		case 19:
			HandleHeartbeat(protocolNo, serialNumber);
			break;
		}
		if (!string.IsNullOrEmpty(client.device_imei))
		{
			string message = "EV04," + client.device_imei + "," + strHex;
			EV04MessageProcessor.ProcessPackage(new List<string> { message }, processor_model);
			return;
		}
		Logger.PrintError($"[EV04] Received protocol {protocolNo:X2} before login from IP {client.remoteIp}");
		DataPool.unknown_package_counter++;
	}

	private void HandleLogin(byte[] packet, string strHex, byte protocolNo, ushort serialNumber, bool isLong)
	{
		try
		{
			int dataStartIndex = (isLong ? 5 : 4);
			if (packet.Length < dataStartIndex + 8)
			{
				return;
			}
			string imei = "";
			for (int i = dataStartIndex; i < dataStartIndex + 8; i++)
			{
				imei += packet[i].ToString("X2");
			}
			if (imei.StartsWith("0"))
			{
				imei = imei.Substring(1);
			}
			client.device_imei = imei;
			TcpConnectionStats.SetDeviceImei(client, imei);
			byte[] response = BuildResponse(protocolNo, serialNumber);
			client.reply(response);
			if (DataPool.deviceImeiMaps.ContainsKey(imei))
			{
				long deviceId = DataPool.deviceImeiMaps[imei];
				if (DataPool.listDevices.ContainsKey(deviceId))
				{
					lock (listTCPClient)
					{
						listTCPClient[imei] = client;
						return;
					}
				}
				DataPool.IncrementLogInfo("EV04_UNDEFINED");
			}
			else
			{
				DataPool.IncrementLogInfo("EV04_UNDEFINED");
			}
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[EV04 Login Error] {ex}");
		}
	}

	private void HandleHeartbeat(byte protocolNo, ushort serialNumber)
	{
		try
		{
			if (string.IsNullOrEmpty(client.device_imei))
			{
				Logger.PrintError("[EV04 Heartbeat] Received heartbeat before login");
				return;
			}
			byte[] response = BuildResponse(protocolNo, serialNumber);
			client.reply(response);
		}
		catch (Exception ex)
		{
			Logger.exLog(client, $"[EV04 Heartbeat Error] {ex}");
		}
	}

	private void HandleGenericPacket(string strHex)
	{
		string message = client.device_imei + ",EV04," + strHex;
		EV04MessageProcessor.ProcessPackage(new List<string> { message }, "EV04_TCP");
	}

	private byte[] BuildResponse(byte protocolNo, ushort serialNumber)
	{
		byte[] response = new byte[10]
		{
			120,
			120,
			5,
			protocolNo,
			(byte)(serialNumber >> 8),
			(byte)(serialNumber & 0xFFu),
			0,
			0,
			0,
			0
		};
		ushort crc = CalculateCrcItu(response, 2, 4);
		response[6] = (byte)(crc >> 8);
		response[7] = (byte)(crc & 0xFFu);
		response[8] = 13;
		response[9] = 10;
		return response;
	}

	private static ushort CalculateCrcItu(byte[] data, int offset, int length)
	{
		ushort crc = ushort.MaxValue;
		for (int i = offset; i < offset + length; i++)
		{
			crc = (ushort)((crc >> 8) ^ CrcTable[(crc ^ data[i]) & 0xFF]);
		}
		return (ushort)(crc ^ 0xFFFFu);
	}
}
