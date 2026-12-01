using System;
using System.Collections.Generic;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public class ProtrackFrameBuffer
{
	private const int SHORT_FRAME_HEADER_SIZE = 3;

	private const int LONG_FRAME_HEADER_SIZE = 4;

	private const int TRAILER_STOP_SIZE = 2;

	private readonly List<byte> accumulated = new List<byte>();

	public int Count => accumulated.Count;

	public void Append(byte[] data, int length)
	{
		accumulated.AddRange(new ArraySegment<byte>(data, 0, length));
	}

	public void Clear()
	{
		accumulated.Clear();
	}

	public bool TryTakeFrame(out byte[] raw)
	{
		raw = Array.Empty<byte>();
		DiscardBytesBeforeStartMarker();
		if (accumulated.Count < 3)
		{
			return false;
		}
		bool isLong = accumulated[0] == 121;
		int headerSize = (isLong ? 4 : 3);
		if (accumulated.Count < headerSize)
		{
			return false;
		}
		int packetLength = (isLong ? ((accumulated[2] << 8) | accumulated[3]) : accumulated[2]);
		int total = headerSize + packetLength + 2;
		if (accumulated.Count < total)
		{
			return false;
		}
		raw = accumulated.GetRange(0, total).ToArray();
		accumulated.RemoveRange(0, total);
		return true;
	}

	private void DiscardBytesBeforeStartMarker()
	{
		for (int i = 0; i + 1 < accumulated.Count; i++)
		{
			if (IsStartMarker(accumulated[i], accumulated[i + 1]))
			{
				if (i > 0)
				{
					accumulated.RemoveRange(0, i);
				}
				return;
			}
		}
		if (accumulated.Count != 0)
		{
			List<byte> list = accumulated;
			int keep = (IsPossibleStartByte(list[list.Count - 1]) ? 1 : 0);
			accumulated.RemoveRange(0, accumulated.Count - keep);
		}
	}

	private static bool IsStartMarker(byte first, byte second)
	{
		if (first == second)
		{
			return IsPossibleStartByte(first);
		}
		return false;
	}

	private static bool IsPossibleStartByte(byte value)
	{
		if (value != 120)
		{
			return value == 121;
		}
		return true;
	}
}
