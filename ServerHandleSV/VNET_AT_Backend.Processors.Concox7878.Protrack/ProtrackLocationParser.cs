using System;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackLocationParser
{
	internal const int OFFSET_DATE_TIME = 0;

	internal const int OFFSET_GPS_INFO = 6;

	internal const int OFFSET_LATITUDE = 7;

	internal const int OFFSET_LONGITUDE = 11;

	internal const int OFFSET_SPEED = 15;

	internal const int OFFSET_COURSE_STATUS = 16;

	internal const int GPS_BLOCK_LENGTH = 18;

	private const int OFFSET_MCC = 18;

	private const int OFFSET_MNC = 20;

	private const int OFFSET_LAC = 22;

	private const int OFFSET_CELL_ID = 24;

	private const int OFFSET_ACC = 28;

	private const int OFFSET_UPLOAD_MODE = 29;

	private const int OFFSET_REUPLOAD = 30;

	private const int OFFSET_MILEAGE = 31;

	private const int NETWORK_BLOCK_LENGTH = 10;

	private const int FULL_INFO_LENGTH = 35;

	internal const double COORDINATE_DIVISOR = 1800000.0;

	internal const ushort MASK_DIFFERENTIAL = 8192;

	internal const ushort MASK_GPS_POSITIONED = 4096;

	internal const ushort MASK_WEST_LONGITUDE = 2048;

	internal const ushort MASK_NORTH_LATITUDE = 1024;

	internal const ushort MASK_COURSE = 1023;

	private const byte ACC_HIGH_VALUE = 1;

	private const byte REUPLOAD_VALUE = 1;

	internal static ProtrackGpsBlock? ParseGpsBlock(ProtrackFrame frame)
	{
		if (!frame.HasInfoBytes(0, 18))
		{
			return null;
		}
		DateTime? timeUtc = ProtrackBytes.ParseDateTimeUtc(frame.raw, frame.InfoIndex(0));
		if (!timeUtc.HasValue)
		{
			return null;
		}
		byte gpsInfo = frame.raw[frame.InfoIndex(6)];
		uint rawLat = ProtrackBytes.ReadUInt32BE(frame.raw, frame.InfoIndex(7));
		uint rawLon = ProtrackBytes.ReadUInt32BE(frame.raw, frame.InfoIndex(11));
		ushort courseStatus = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(16));
		double latitude = (double)rawLat / 1800000.0;
		double longitude = (double)rawLon / 1800000.0;
		if ((courseStatus & 0x400) == 0)
		{
			latitude = 0.0 - latitude;
		}
		if ((courseStatus & 0x800u) != 0)
		{
			longitude = 0.0 - longitude;
		}
		return new ProtrackGpsBlock
		{
			time_utc = timeUtc.Value,
			gps_info_length = ((gpsInfo >> 4) & 0xF),
			satellite_count = (gpsInfo & 0xF),
			latitude = latitude,
			longitude = longitude,
			speed_kph = frame.raw[frame.InfoIndex(15)],
			course = (courseStatus & 0x3FF),
			gps_positioned = ((courseStatus & 0x1000) != 0),
			differential_positioning = ((courseStatus & 0x2000) != 0)
		};
	}

	public static ProtrackGpsData? Parse(ProtrackFrame frame)
	{
		ProtrackGpsBlock block = ParseGpsBlock(frame);
		if (block == null)
		{
			return null;
		}
		ProtrackGpsData data = new ProtrackGpsData
		{
			time_utc = block.time_utc,
			gps_info_length = block.gps_info_length,
			satellite_count = block.satellite_count,
			latitude = block.latitude,
			longitude = block.longitude,
			speed_kph = block.speed_kph,
			course = block.course,
			gps_positioned = block.gps_positioned,
			differential_positioning = block.differential_positioning
		};
		ApplyNetworkFields(frame, data);
		ApplyUploadFields(frame, data);
		return data;
	}

	private static void ApplyNetworkFields(ProtrackFrame frame, ProtrackGpsData data)
	{
		if (frame.HasInfoBytes(18, 10))
		{
			data.mcc = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(18));
			data.mnc = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(20));
			data.lac = ProtrackBytes.ReadUInt16BE(frame.raw, frame.InfoIndex(22));
			data.cell_id = ProtrackBytes.ReadUInt32BE(frame.raw, frame.InfoIndex(24));
		}
	}

	private static void ApplyUploadFields(ProtrackFrame frame, ProtrackGpsData data)
	{
		if (frame.HasInfoBytes(28, 1))
		{
			data.acc_high = frame.raw[frame.InfoIndex(28)] == 1;
		}
		if (frame.HasInfoBytes(29, 1))
		{
			data.upload_mode = frame.raw[frame.InfoIndex(29)];
		}
		if (frame.HasInfoBytes(30, 1))
		{
			data.is_reupload = frame.raw[frame.InfoIndex(30)] == 1;
		}
		if (frame.HasInfoBytes(31, 4))
		{
			data.has_mileage = true;
			data.mileage_meters = ProtrackBytes.ReadUInt32BE(frame.raw, frame.InfoIndex(31));
		}
		if (frame.info_length > 35)
		{
			data.unknown_extension = ProtrackBytes.ToHex(frame.raw, frame.InfoIndex(35), frame.info_length - 35);
		}
	}
}
