using System;
using System.Linq;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.Others;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.Concox7878.Protrack;

public static class ProtrackDeviceApplier
{
	private const int DEVICE_TIMEZONE_OFFSET_HOURS = 7;

	private const int MISSED_STOP_PACKAGE_SECONDS = 300;

	public static void ApplyPackageTime(DeviceInfo device, DateTime timeUtc)
	{
		device.TimestampUTC = MF.ToTimestamp(timeUtc);
		device.DateTime = ToDeviceLocalTime(timeUtc);
		device.Date = MF.FixDateMonth00Error(device.DateTime.ToString("ddMMyy"));
		device.Time = device.DateTime.ToString("HHmmss");
		device.UpdateTimeUTC = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();
		device.DateTimeValue = new DateTimeOffset(device.DateTime).ToUnixTimeSeconds();
	}

	public static DateTime ToDeviceLocalTime(DateTime timeUtc)
	{
		return DateTime.SpecifyKind(timeUtc.AddHours(7.0), DateTimeKind.Unspecified);
	}

	public static void ApplyGps(ProtrackGpsData data, DeviceInfo device)
	{
		ApplyPackageTime(device, data.time_utc);
		ApplyCoordinates(device, data.latitude, data.longitude, data.gps_positioned, data.satellite_count);
		device.GPS.Speed = data.speed_kph;
		device.GPS.Velocity = data.speed_kph;
		device.GPS.Heading = data.course;
		device.GPS.Cource = data.course;
		if (data.has_mileage)
		{
			device.GPS.Mileage = data.mileage_meters;
		}
		device.General.Input = (data.acc_high ? 1 : 0);
		device.General.InputObj.ACC = device.General.Input;
		device.General.Status = ResolveStatus(data.gps_positioned, data.speed_kph);
		ApplyServingCell(device, data.mcc, data.mnc, data.lac, data.cell_id);
		if (!device.PackageTypes.Contains(Constants.PackageType.GPS))
		{
			device.PackageTypes.Add(Constants.PackageType.GPS);
		}
		device.Valid = true;
		device.need_to_update = true;
	}

	public static void ApplyAlarm(ProtrackAlarmData data, DeviceInfo device)
	{
		ApplyPackageTime(device, data.time_utc);
		ApplyCoordinates(device, data.latitude, data.longitude, data.gps_positioned, data.satellite_count);
		device.GPS.Speed = data.speed_kph;
		device.GPS.Velocity = data.speed_kph;
		device.GPS.Heading = data.course;
		device.GPS.Cource = data.course;
		device.General.Input = (data.acc_high ? 1 : 0);
		device.General.InputObj.ACC = device.General.Input;
		device.General.BatteryIsCharged = data.charging;
		device.General.BatteryLevel = data.voltage_level;
		device.General.BatteryPercent = ProtrackStatusParser.ParseBatteryPercent(data.voltage_level);
		device.General.GSMSignal = data.gsm_signal_level;
		device.General.GsmLevel = MF.ParseGsmPercentConcox(data.gsm_signal_level);
		device.General.Status = ResolveStatus(data.gps_positioned, data.speed_kph);
		ApplyServingCell(device, data.mcc, data.mnc, data.lac, data.cell_id);
		device.AlarmType = data.alarm_type;
		BuildAlert(device, ProtrackAlarmParser.MapAlarmType(data.alarm_type));
		if (!device.PackageTypes.Contains(Constants.PackageType.GPS))
		{
			device.PackageTypes.Add(Constants.PackageType.GPS);
		}
		device.Valid = true;
		device.need_to_update = true;
	}

	private static void ApplyCoordinates(DeviceInfo device, double latitude, double longitude, bool gpsPositioned, int satelliteCount)
	{
		device.General.Satellite = satelliteCount;
		if (latitude != 0.0 && longitude != 0.0)
		{
			device.GPS.Latitude = latitude;
			device.GPS.Longitude = longitude;
			device.NoGPS = !gpsPositioned;
		}
		else
		{
			device.NoGPS = true;
		}
	}

	private static Constants.DevStatus ResolveStatus(bool gpsPositioned, int speedKph)
	{
		if (!gpsPositioned)
		{
			return Constants.DevStatus.LOST_GPS;
		}
		if (speedKph <= 0)
		{
			return Constants.DevStatus.STOPPED;
		}
		return Constants.DevStatus.RUNNING;
	}

	private static void ApplyServingCell(DeviceInfo device, int mcc, int mnc, int lac, uint cellId)
	{
		device.GPS.Lbs.net_mcc = mcc;
		device.GPS.Lbs.net_mnc = mnc;
		device.GPS.Lbs.net_lac = lac;
		device.GPS.Lbs.net_cellid = (int)cellId;
	}

	private static void BuildAlert(DeviceInfo device, Constants.EventType eventType)
	{
		if (eventType != 0)
		{
			device.Alerts.Add(new AlertModel
			{
				Type = "Device",
				Message = eventType.ToString(),
				TypeOfEvent = eventType,
				GeofenceId = device.LastData.Geofence.Id,
				GeofenceName = device.LastData.Geofence.Name,
				UserId = device.User.Id,
				DeviceId = device.Id,
				DeviceName = device.Name,
				Latitude = device.GPS.Latitude,
				Longitude = device.GPS.Longitude,
				Address = device.GPS.Address,
				SerialNumber = device.IMEI
			});
		}
	}

	public static void ApplyHeartbeat(ProtrackHeartbeatData data, DeviceInfo device)
	{
		device.General.BatteryIsCharged = data.charging;
		device.General.BatteryLevel = data.voltage_level;
		device.General.BatteryPercent = ProtrackStatusParser.ParseBatteryPercent(data.voltage_level);
		device.General.GSMSignal = data.gsm_signal_level;
		device.General.GsmLevel = MF.ParseGsmPercentConcox(data.gsm_signal_level);
		device.General.Input = (data.acc_high ? 1 : 0);
		device.General.InputObj.ACC = device.General.Input;
		if (device.General.Satellite > 0)
		{
			device.NoGPS = !data.gps_tracking_on;
		}
		DateTime utcNow = DateTime.UtcNow;
		ApplyPackageTime(device, utcNow);
		ResetSpeedIfGpsPackageMissed(device, MF.ToTimestamp(utcNow));
		if (!device.PackageTypes.Contains(Constants.PackageType.General))
		{
			device.PackageTypes.Add(Constants.PackageType.General);
		}
		device.Valid = true;
		device.need_to_update = true;
	}

	private static void ResetSpeedIfGpsPackageMissed(DeviceInfo device, long nowTimestamp)
	{
		if (nowTimestamp - device.LastTimeCalculateGPS > 300 && !(device.GPS.Speed <= 0.0))
		{
			device.GPS.Speed = 0.0;
			device.General.Status = ((!device.NoGPS) ? Constants.DevStatus.STOPPED : Constants.DevStatus.LOST_GPS);
		}
	}

	public static void ApplyInfoTransmission(ProtrackInfoTransData data, DeviceInfo device)
	{
		device.Utilities.U_ID = data.information_type.ToString("X2");
		if (!device.PackageTypes.Contains(Constants.PackageType.User))
		{
			device.PackageTypes.Add(Constants.PackageType.User);
		}
		if (data.has_external_voltage)
		{
			device.General.PowerVol = data.external_voltage;
			if (!device.PackageTypes.Contains(Constants.PackageType.General))
			{
				device.PackageTypes.Add(Constants.PackageType.General);
			}
		}
		if (!string.IsNullOrEmpty(data.iccid))
		{
			device.Utilities.Obd.VinNumber = data.iccid;
			if (!device.PackageTypes.Contains(Constants.PackageType.OBD))
			{
				device.PackageTypes.Add(Constants.PackageType.OBD);
			}
		}
		device.need_to_update = true;
	}

	public static void ApplyLbs(ProtrackLbsData data, DeviceInfo device)
	{
		if (data.cells.Count != 0)
		{
			ProtrackCell strongest = data.cells.OrderByDescending((ProtrackCell c) => c.rssi).First();
			device.GPS.Lbs.net_mcc = data.mcc;
			device.GPS.Lbs.net_mnc = data.mnc;
			device.GPS.Lbs.net_lac = strongest.lac;
			device.GPS.Lbs.net_cellid = (int)strongest.cell_id;
			device.GPS.Lbs.signal = strongest.rssi;
			device.need_to_update = true;
		}
	}

	public static void ApplyWifi(ProtrackWifiData data, DeviceInfo device)
	{
		device.GPS.Lbs.net_mcc = data.mcc;
		device.GPS.Lbs.net_mnc = data.mnc;
		device.GPS.Lbs.net_lac = data.lac;
		device.GPS.Lbs.net_cellid = (int)data.cell_id;
		device.GPS.Lbs.signal = data.rssi;
		device.need_to_update = true;
	}
}
