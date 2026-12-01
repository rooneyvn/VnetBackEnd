using System;
using System.Collections.Generic;
using System.Net.Sockets;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackTCPProcessor
{
	public byte[] DataBuff = new byte[2048];

	private const int MAX_ACCUMULATED_BYTES = 8192;

	public static Dictionary<string, DeviceClient> listTCPClient = new Dictionary<string, DeviceClient>();

	public Socket socket;

	public DeviceClient client;

	private readonly ProtrackFrameBuffer frameBuffer = new ProtrackFrameBuffer();

	private const int INFO_TYPE_OFFSET = 0;

	public ProtrackTCPProcessor(Socket s, DeviceClient c)
	{
		socket = s;
		client = c;
	}

	public int GatherPacket(int nbByte)
	{
		if (nbByte <= 0)
		{
			return 0;
		}
		frameBuffer.Append(DataBuff, nbByte);
		if (frameBuffer.Count > 8192)
		{
			Logger.PrintError($"[Protrack] Buffer overflow from IP {client.remoteIp}, discarding {frameBuffer.Count} bytes");
			frameBuffer.Clear();
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			return 0;
		}
		byte[] raw;
		while (frameBuffer.TryTakeFrame(out raw))
		{
			try
			{
				ProcessRawFrame(raw);
			}
			catch (Exception ex)
			{
				Logger.exLog(client, ex.ToString());
			}
		}
		return 0;
	}

	private void ProcessRawFrame(byte[] raw)
	{
		string strHex = Convert.ToHexString(raw);
		string error;
		ProtrackFrame frame = ProtrackFrame.TryParse(raw, out error);
		if (frame == null)
		{
			Logger.PrintError($"[Protrack] Invalid frame from IP {client.remoteIp} ({error}), raw: {strHex}");
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
		}
		else if (!frame.is_crc_valid)
		{
			Logger.PrintError($"[Protrack] CRC mismatch from IP {client.remoteIp} (received {frame.received_crc:X4}, computed {frame.computed_crc:X4}), raw: {strHex}");
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
		}
		else
		{
			DataPool.IncrementLogInfo("PROTRACK");
			SendAcknowledgement(frame);
			if (frame.protocol == 1)
			{
				HandleLogin(frame, strHex);
			}
			else
			{
				ForwardToMessageProcessor(frame, strHex);
			}
		}
	}

	private void SendAcknowledgement(ProtrackFrame frame)
	{
		byte[] response = frame.protocol switch
		{
			1 => ProtrackCrc.BuildShortAck78(1, frame.serial), 
			19 => ProtrackCrc.BuildShortAck78(19, frame.serial), 
			50 => ProtrackCrc.BuildShortAck78(38, frame.serial), 
			148 => BuildInfoTransmissionAck(frame), 
			_ => null, 
		};
		if (response != null)
		{
			client.reply(response);
		}
	}

	private static byte[]? BuildInfoTransmissionAck(ProtrackFrame frame)
	{
		if (!frame.HasInfoBytes(0, 1))
		{
			return null;
		}
		return ProtrackCrc.BuildAck94(frame.raw[frame.InfoIndex(0)], frame.serial);
	}

	private void HandleLogin(ProtrackFrame frame, string strHex)
	{
		ProtrackLoginData login = ProtrackStatusParser.ParseLogin(frame);
		if (login == null || string.IsNullOrEmpty(login.imei))
		{
			Logger.PrintError("[Protrack] Malformed login from IP " + client.remoteIp + ", raw: " + strHex);
			DataPool.IncrementLogInfo("PROTRACK_PARSE_ERROR");
			return;
		}
		client.device_imei = login.imei;
		TcpConnectionStats.SetDeviceImei(client, login.imei);
		if (!IsDeviceRegistered(login.imei))
		{
			DataPool.IncrementLogInfo("PROTRACK_UNDEFINED");
			return;
		}
		lock (listTCPClient)
		{
			listTCPClient[login.imei] = client;
		}
	}

	private static bool IsDeviceRegistered(string imei)
	{
		if (!DataPool.deviceImeiMaps.TryGetValue(imei, out var device_id))
		{
			return false;
		}
		return DataPool.listDevices.ContainsKey(device_id);
	}

	private void ForwardToMessageProcessor(ProtrackFrame frame, string strHex)
	{
		if (string.IsNullOrEmpty(client.device_imei))
		{
			Logger.PrintError($"[Protrack] Received protocol {frame.protocol:X2} before login from IP {client.remoteIp}");
			DataPool.unknown_package_counter++;
			return;
		}
		string message = $"{"PROTRACK"},{client.device_imei},{strHex}";
		int notLogged = ProtrackMessageProcessor.ProcessPackage(new List<string> { message });
		if (notLogged > 0)
		{
			DataPool.IncrementLogInfo("PROTRACK_UNDEFINED", notLogged);
		}
	}
}
