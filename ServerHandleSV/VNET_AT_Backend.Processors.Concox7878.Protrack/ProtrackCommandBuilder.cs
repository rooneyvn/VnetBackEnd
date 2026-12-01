using System;
using System.Text;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackCommandBuilder
{
	private const int SERVER_FLAG_SIZE = 4;

	private const int PACKET_LENGTH_OVERHEAD = 10;

	private const int MAX_COMMAND_LENGTH = 240;

	public static byte[] BuildOnlineCommand(string command, uint serverFlag, ushort serial)
	{
		if (string.IsNullOrEmpty(command))
		{
			throw new ArgumentException("command is empty", "command");
		}
		byte[] commandBytes = Encoding.ASCII.GetBytes(command);
		if (commandBytes.Length > 240)
		{
			throw new ArgumentException($"command exceeds {240} bytes", "command");
		}
		byte packetLength = (byte)(commandBytes.Length + 10);
		byte lengthOfCommand = (byte)(4 + commandBytes.Length);
		byte[] crcInput = BuildCrcInput(packetLength, lengthOfCommand, serverFlag, commandBytes, serial);
		ushort crc = ProtrackCrc.ComputeCrcItu(crcInput);
		byte[] frame = new byte[crcInput.Length + 6];
		frame[0] = 120;
		frame[1] = 120;
		Array.Copy(crcInput, 0, frame, 2, crcInput.Length);
		frame[^4] = (byte)(crc >> 8);
		frame[^3] = (byte)crc;
		frame[^2] = 13;
		frame[^1] = 10;
		return frame;
	}

	private static byte[] BuildCrcInput(byte packetLength, byte lengthOfCommand, uint serverFlag, byte[] commandBytes, ushort serial)
	{
		byte[] input = new byte[7 + commandBytes.Length + 2];
		int pos = 0;
		input[pos++] = packetLength;
		input[pos++] = 128;
		input[pos++] = lengthOfCommand;
		input[pos++] = (byte)(serverFlag >> 24);
		input[pos++] = (byte)(serverFlag >> 16);
		input[pos++] = (byte)(serverFlag >> 8);
		input[pos++] = (byte)serverFlag;
		Array.Copy(commandBytes, 0, input, pos, commandBytes.Length);
		pos += commandBytes.Length;
		input[pos++] = (byte)(serial >> 8);
		input[pos] = (byte)serial;
		return input;
	}
}
