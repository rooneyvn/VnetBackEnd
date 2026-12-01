using System;
using System.Text;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackNetworkParser
{
	private const int LBS_OFFSET_DATE_TIME = 0;

	private const int LBS_OFFSET_TA = 6;

	private const int LBS_OFFSET_MCC = 7;

	private const int LBS_OFFSET_MNC = 9;

	private const int LBS_OFFSET_CELL_NUMBER = 10;

	private const int LBS_OFFSET_CELLS = 11;

	private const int LBS_HEADER_LENGTH = 11;

	private const int LBS_CELL_SLOT_COUNT = 5;

	private const int LBS_CELL_SLOT_SIZE = 6;

	private const int LBS_CELL_ID_SIZE = 3;

	private const int WIFI_OFFSET_DATE_TIME = 0;

	private const int WIFI_OFFSET_MCC = 6;

	private const int WIFI_OFFSET_MNC = 8;

	private const int WIFI_OFFSET_LAC = 10;

	private const int WIFI_OFFSET_CELL_ID = 12;

	private const int WIFI_OFFSET_RSSI = 16;

	private const int WIFI_SERVING_CELL_LENGTH = 17;

	private const int WIFI_NEIGHBOR_SLOT_COUNT = 5;

	private const int WIFI_NEIGHBOR_SLOT_SIZE = 7;

	private const int WIFI_TA_AND_COUNT_SIZE = 2;

	private const int WIFI_AP_SLOT_COUNT = 5;

	private const int WIFI_AP_SLOT_SIZE = 7;

	private const int WIFI_MAC_SIZE = 6;

	private const int CMD_OFFSET_SERVER_FLAG = 0;

	private const int CMD_OFFSET_CONTENT_CODE = 4;

	private const int CMD_OFFSET_CONTENT = 5;

	private const int CMD_HEADER_LENGTH = 5;

	public const byte CONTENT_CODE_ASCII = 1;

	public const byte CONTENT_CODE_UTF16BE = 2;

	public static ProtrackLbsData? ParseLbs(ProtrackFrame frame)
	{
		if (!frame.HasInfoBytes(0, 11))
		{
			return null;
		}
		DateTime? timeUtc = ProtrackBytes.ParseDateTimeUtc(frame.raw, frame.InfoIndex(0));
		if (!timeUtc.HasValue)
		{
			return null;
		}
		ProtrackLbsData data = new ProtrackLbsData
		{
			time_utc = timeUtc.Value,
			timing_advance = frame.raw[frame.InfoIndex(6)],
			mcc = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(7)),
			mnc = frame.raw[frame.InfoIndex(9)],
			cell_number = frame.raw[frame.InfoIndex(10)]
		};
		int validSlots = Math.Min((int)data.cell_number, 5);
		for (int i = 0; i < validSlots; i++)
		{
			int slotOffset = 11 + i * 6;
			if (!frame.HasInfoBytes(slotOffset, 6))
			{
				break;
			}
			int index = frame.InfoIndex(slotOffset);
			data.cells.Add(new ProtrackCell
			{
				lac = ProtrackBytes.ReadUInt16BE(frame.raw, index),
				cell_id = ProtrackBytes.ReadUInt24BE(frame.raw, index + 2),
				rssi = frame.raw[index + 2 + 3]
			});
		}
		return data;
	}

	public static ProtrackWifiData? ParseWifi(ProtrackFrame frame)
	{
		if (!frame.HasInfoBytes(0, 17))
		{
			return null;
		}
		DateTime? timeUtc = ProtrackBytes.ParseDateTimeUtc(frame.raw, frame.InfoIndex(0));
		if (!timeUtc.HasValue)
		{
			return null;
		}
		ProtrackWifiData data = new ProtrackWifiData
		{
			time_utc = timeUtc.Value,
			mcc = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(6)),
			mnc = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(8)),
			lac = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(10)),
			cell_id = ProtrackBytes.ReadUInt32BE(frame.raw, frame.InfoIndex(12)),
			rssi = frame.raw[frame.InfoIndex(16)]
		};
		int offset = ReadWifiNeighborCells(frame, data);
		ReadWifiAccessPoints(frame, data, offset);
		return data;
	}

	private static int ReadWifiNeighborCells(ProtrackFrame frame, ProtrackWifiData data)
	{
		int remaining = frame.info_length - 17 - 2;
		int slotCount = ((remaining > 0) ? Math.Min(5, remaining / 7) : 0);
		for (int i = 0; i < slotCount; i++)
		{
			int slotOffset = 17 + i * 7;
			int index = frame.InfoIndex(slotOffset);
			data.neighbor_cells.Add(new ProtrackCell
			{
				lac = ProtrackBytes.ReadUInt16BE(frame.raw, index),
				cell_id = ProtrackBytes.ReadUInt32BE(frame.raw, index + 2),
				rssi = frame.raw[index + 6]
			});
		}
		int taOffset = 17 + slotCount * 7;
		if (!frame.HasInfoBytes(taOffset, 2))
		{
			return taOffset;
		}
		data.timing_advance = frame.raw[frame.InfoIndex(taOffset)];
		data.wifi_number = frame.raw[frame.InfoIndex(taOffset + 1)];
		return taOffset + 2;
	}

	private static void ReadWifiAccessPoints(ProtrackFrame frame, ProtrackWifiData data, int offset)
	{
		int slotCount = Math.Min((int)data.wifi_number, 5);
		for (int i = 0; i < slotCount; i++)
		{
			int slotOffset = offset + i * 7;
			if (frame.HasInfoBytes(slotOffset, 7))
			{
				int index = frame.InfoIndex(slotOffset);
				data.wifi_aps.Add(new ProtrackWifiAp
				{
					mac_address = ProtrackBytes.FormatMacAddress(frame.raw, index),
					signal_strength = frame.raw[index + 6]
				});
				continue;
			}
			break;
		}
	}

	public static ProtrackCommandResponseData? ParseCommandResponse(ProtrackFrame frame)
	{
		if (!frame.HasInfoBytes(0, 5))
		{
			return null;
		}
		byte contentCode = frame.raw[frame.InfoIndex(4)];
		int contentLength = frame.info_length - 5;
		int contentIndex = frame.InfoIndex(5);
		string text = ((contentLength > 0) ? (contentCode switch
		{
			1 => Encoding.ASCII.GetString(frame.raw, contentIndex, contentLength), 
			2 => Encoding.BigEndianUnicode.GetString(frame.raw, contentIndex, contentLength), 
			_ => ProtrackBytes.ToHex(frame.raw, contentIndex, contentLength), 
		}) : string.Empty);
		string content = text;
		return new ProtrackCommandResponseData
		{
			server_flag = ProtrackBytes.ReadUInt32BE(frame.raw, frame.InfoIndex(0)),
			content_code = contentCode,
			content = content
		};
	}
}
