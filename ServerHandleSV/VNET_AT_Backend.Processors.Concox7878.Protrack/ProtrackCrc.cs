using System;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackCrc
{
	private const ushort CRC_ITU_REVERSED_POLYNOMIAL = 33800;

	private const ushort CRC_ITU_INITIAL_FCS = ushort.MaxValue;

	private const byte SHORT_ACK_PACKET_LENGTH = 5;

	private const ushort ACK_94_PACKET_LENGTH = 6;

	public static ushort ComputeCrcItu(ReadOnlySpan<byte> data)
	{
		ushort fcs = ushort.MaxValue;
		ReadOnlySpan<byte> readOnlySpan = data;
		for (int j = 0; j < readOnlySpan.Length; j++)
		{
			byte b = readOnlySpan[j];
			fcs ^= b;
			for (int i = 0; i < 8; i++)
			{
				fcs = (((fcs & 1) == 0) ? ((ushort)(fcs >> 1)) : ((ushort)((uint)(fcs >> 1) ^ 0x8408u)));
			}
		}
		return (ushort)(~fcs);
	}

	public static byte[] BuildShortAck78(byte protocol, ushort serial)
	{
		Span<byte> crcInput = stackalloc byte[4];
		crcInput[0] = 5;
		crcInput[1] = protocol;
		crcInput[2] = (byte)(serial >> 8);
		crcInput[3] = (byte)serial;
		ushort crc = ComputeCrcItu(crcInput);
		byte[] obj = new byte[10] { 120, 120, 5, 0, 0, 0, 0, 0, 13, 10 };
		obj[3] = protocol;
		obj[4] = (byte)(serial >> 8);
		obj[5] = (byte)serial;
		obj[6] = (byte)(crc >> 8);
		obj[7] = (byte)crc;
		return obj;
	}

	public static byte[] BuildAck94(byte subtype, ushort serial)
	{
		Span<byte> crcInput = stackalloc byte[6];
		crcInput[0] = 0;
		crcInput[1] = 6;
		crcInput[2] = 148;
		crcInput[3] = subtype;
		crcInput[4] = (byte)(serial >> 8);
		crcInput[5] = (byte)serial;
		ushort crc = ComputeCrcItu(crcInput);
		byte[] obj = new byte[12]
		{
			121, 121, 0, 6, 148, 0, 0, 0, 0, 0,
			13, 10
		};
		obj[5] = subtype;
		obj[6] = (byte)(serial >> 8);
		obj[7] = (byte)serial;
		obj[8] = (byte)(crc >> 8);
		obj[9] = (byte)crc;
		return obj;
	}
}
