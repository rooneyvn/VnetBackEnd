using System;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackFrame
{
	public const byte START_BIT_SHORT = 120;

	public const byte START_BIT_LONG = 121;

	public const byte STOP_BIT_1 = 13;

	public const byte STOP_BIT_2 = 10;

	public const byte PROTOCOL_LOGIN = 1;

	public const byte PROTOCOL_HEARTBEAT = 19;

	public const byte PROTOCOL_COMMAND_RESPONSE = 33;

	public const byte PROTOCOL_GPS = 49;

	public const byte PROTOCOL_ALARM = 50;

	public const byte PROTOCOL_WIFI = 51;

	public const byte PROTOCOL_LBS = 80;

	public const byte PROTOCOL_ONLINE_COMMAND = 128;

	public const byte PROTOCOL_INFO_TRANSMISSION = 148;

	public const byte PROTOCOL_ALARM_ACK = 38;

	private const int MIN_PACKET_LENGTH = 5;

	private const int TRAILER_SIZE = 6;

	public bool is_long_frame { get; set; }

	public ushort packet_length { get; set; }

	public byte protocol { get; set; }

	public ushort serial { get; set; }

	public ushort received_crc { get; set; }

	public ushort computed_crc { get; set; }

	public bool is_crc_valid { get; set; }

	public byte[] raw { get; set; } = Array.Empty<byte>();


	public int info_offset { get; set; }

	public int info_end { get; set; }

	public int info_length => info_end - info_offset;

	public string raw_hex => Convert.ToHexString(raw);

	public bool HasInfoBytes(int infoRelativeOffset, int count)
	{
		if (infoRelativeOffset < 0 || count < 0)
		{
			return false;
		}
		return info_offset + infoRelativeOffset + count <= info_end;
	}

	public int InfoIndex(int infoRelativeOffset)
	{
		return info_offset + infoRelativeOffset;
	}

	public static ProtrackFrame? TryParse(byte[] raw, out string error)
	{
		error = string.Empty;
		if (raw.Length < 10)
		{
			error = "frame too short";
			return null;
		}
		bool isLong = raw[0] == 121;
		if (raw[0] != raw[1] || (raw[0] != 120 && raw[0] != 121))
		{
			error = "invalid start marker";
			return null;
		}
		int headerSize = (isLong ? 4 : 3);
		ushort packetLength = (isLong ? ProtrackBytes.ReadUInt16BE(raw, 2) : raw[2]);
		if (packetLength < 5)
		{
			error = $"packet length {packetLength} below minimum";
			return null;
		}
		int total = headerSize + packetLength + 2;
		if (raw.Length != total)
		{
			error = $"frame size {raw.Length} != expected {total}";
			return null;
		}
		if (raw[total - 2] != 13 || raw[total - 1] != 10)
		{
			error = "missing stop marker 0D0A";
			return null;
		}
		return BuildFrame(raw, isLong, headerSize, packetLength, total);
	}

	private static ProtrackFrame BuildFrame(byte[] raw, bool isLong, int headerSize, ushort packetLength, int total)
	{
		int serialOffset = total - 6;
		int crcOffset = total - 4;
		ushort computed = ProtrackCrc.ComputeCrcItu(raw.AsSpan(2, crcOffset - 2));
		ushort received = ProtrackBytes.ReadUInt16BE(raw, crcOffset);
		return new ProtrackFrame
		{
			is_long_frame = isLong,
			packet_length = packetLength,
			protocol = raw[headerSize],
			serial = ProtrackBytes.ReadUInt16BE(raw, serialOffset),
			received_crc = received,
			computed_crc = computed,
			is_crc_valid = (received == computed),
			raw = raw,
			info_offset = headerSize + 1,
			info_end = serialOffset
		};
	}
}
