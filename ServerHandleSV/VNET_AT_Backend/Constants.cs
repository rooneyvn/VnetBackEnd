using System;

namespace VNET_AT_Backend;

public static class Constants
{
	public enum StorageType
	{
		Unbox = 0,
		Box9 = 27,
		Aithings = 28,
		Smbox = 29,
		Box10 = 30
	}

	public enum PackageType
	{
		Base = 10,
		PhotoInfo,
		General,
		GPS,
		Driver,
		Measurement,
		Speed,
		User,
		SIM,
		OBD,
		ZLog,
		DriverLogin,
		DriverLogout,
		RFIDOnlyDriverLogin,
		RFIDOnlyDriverLogout,
		SimNumber
	}

	public enum SimStatusType
	{
		Normal,
		CUSD,
		GPRS
	}

	public enum DevStatus
	{
		RUNNING,
		STOPPED,
		LOST_GPS,
		LOST_GPRS
	}

	public enum PackageGroup
	{
		SYSTEM,
		BASIC,
		TRACKING
	}

	public enum EventType
	{
		none = 0,
		battery_low = 1,
		external_power_cut = 2,
		sos = 3,
		shock = 4,
		geofence_in = 5,
		geofence_out = 6,
		overspeed = 7,
		external_power_weak = 8,
		open_cover = 9,
		pull = 10,
		external_power_connected = 11,
		moving = 12,
		door_open = 13,
		door_close = 14,
		device_unattached = 15,
		device_attached = 16,
		switch_sea = 17,
		switch_land = 18,
		stop_overtime = 19,
		battery_high = 20,
		external_power_low = 21,
		external_power_high = 22,
		vin_number_change = 23,
		ignition = 24,
		ignition_stop = 25,
		ignition_on = 26,
		ignition_off = 27,
		fuel_leak = 28,
		fuel_add = 29,
		enter_gps_dead = 30,
		exit_gps_dead = 31,
		temperature_low = 32,
		temperature_high = 33,
		StreamaxAlarm3 = 50,
		StreamaxAlarm5 = 51,
		StreamaxAlarm6 = 52,
		StreamaxAlarm7 = 53,
		StreamaxAlarm8 = 54,
		StreamaxAlarm9 = 55,
		StreamaxAlarm10 = 56,
		StreamaxAlarm11 = 57,
		StreamaxAlarm12 = 58,
		StreamaxAlarm13 = 59,
		StreamaxAlarm17 = 60,
		StreamaxAlarm18 = 61,
		StreamaxAlarm33 = 62,
		StreamaxAlarm36 = 63,
		StreamaxAlarm50 = 64,
		StreamaxAlarm51 = 65,
		StreamaxAlarm52 = 66,
		StreamaxAlarm53 = 67,
		StreamaxAlarm54 = 68,
		StreamaxAlarm55 = 69,
		StreamaxAlarm56 = 70,
		StreamaxAlarm57 = 71,
		StreamaxAlarm58 = 72,
		StreamaxAlarm59 = 73,
		StreamaxAlarm60 = 74,
		StreamaxAlarm61 = 75,
		StreamaxAlarm62 = 76,
		StreamaxAlarm63 = 77,
		StreamaxAlarm160 = 78,
		StreamaxAlarm162 = 79,
		StreamaxAlarm163 = 80,
		StreamaxAlarm164 = 81,
		StreamaxAlarm165 = 82,
		StreamaxAlarm166 = 83,
		StreamaxAlarm17007 = 84,
		StreamaxAlarm18006 = 85,
		StreamaxAlarm18007 = 86,
		StreamaxAlarm18010 = 87,
		StreamaxAlarm18011 = 88,
		StreamaxAlarm502 = 89,
		StreamaxAlarm503 = 90
	}

	public enum TCPPackageType
	{
		LOGIN = 0,
		GPS_1 = 13056,
		GPS_2 = 13296,
		GENERAL_1 = 13312,
		GENERAL_2 = 13552,
		GPS_GENERAL = 14080,
		MEASURE_1 = 39424,
		MEASURE_2 = 39664,
		IMAGE_1 = 38912,
		IMAGE_2 = 39152,
		SPEED_1 = 38400,
		SPEED_2 = 38640,
		DRIVER_1 = 38656,
		DRIVER_2 = 38896,
		USER_1 = 39168,
		USER_2 = 39408,
		ALERT = 64000,
		OBD = 16384
	}

	public enum TCPUserDataType
	{
		RS232_1 = 1,
		RS232_2 = 2,
		QCVN31_2014 = 6,
		SIM_CUSD = 7,
		CONFIG = 8,
		SYSTEM_STATUS = 9,
		NOTIFICATION = 10,
		SIM_CCID = 11,
		SIM_NUMBER = 12
	}

	public enum DriverAction
	{
		LOGOUT,
		LOGIN,
		UPDATE
	}

	public enum AithingsPackageType
	{
		GPS = 1,
		General,
		Measurement,
		Driver,
		Speed,
		DriverViolation
	}

	public static string APP_VERSION = "2.3.2-tcp-common";

	public static string APP_WHATNEWS = "Using one TCP port to handle both EV04 and TG102 device";

	public const double Timezone = 0.0;

	public const string PROTOCOL = "VNETGPS_2014";

	public const string HEAD = "2424";

	public const string TEMPLATE_SEND_COMMAND = "24240200{0}2323";

	public const string PACKAGE_CODE_LOGIN = "0000";

	public const string PACKAGE_CODE_LBS = "3200";

	public const string PACKAGE_CODE_SLEEP = "0100";

	public const string PACKAGE_CODE_NOTIFY = "FA00";

	public const string PACKAGE_CODE_COMMAND = "0200";

	public const string PACKAGE_CODE_LOG = "F0";

	public const string PACKAGE_CODE_GPS = "3300";

	public const string PACKAGE_CODE_GPS_HISTORY = "33F0";

	public const string PACKAGE_CODE_GENERAL_STATE = "3400";

	public const string PACKAGE_CODE_GENERAL_STATE_HISTORY = "34F0";

	public const string PACKAGE_CODE_GPS_AND_STATE = "3700";

	public const int PACKAGE_CODE_GPS_HAS_STATUS_LENGTH = 96;

	public const int PACKAGE_CODE_GPS_HAS_STATUS_AND_SENSOR_LENGTH = 112;

	public const string PACKAGE_CODE_MEASUREMENT = "9A00";

	public const string PACKAGE_CODE_MEASUREMENT_HISTORY = "9AF0";

	public const string PACKAGE_CODE_QCVN_SPEED = "9600";

	public const string PACKAGE_CODE_QCVN_SPEED_HISTORY = "96F0";

	public const string PACKAGE_CODE_QCVN_DRIVER = "9700";

	public const string PACKAGE_CODE_QCVN_DRIVER_HISTORY = "97F0";

	public const string PACKAGE_CODE_IMAGE = "9800";

	public const string PACKAGE_CODE_IMAGE_HISTORY = "98F0";

	public const string PACKAGE_CODE_USER = "9900";

	public const string PACKAGE_CODE_USER_HISTORY = "99F0";

	public const string PACKAGE_SIM_INFO = "0800";

	public const string PACKAGE_SIM_CURS_INFO = "0700";

	public const string PACKAGE_SIM_ICCID_INFO = "0B00";

	public const string PACKAGE_SIM_NUMBER_INFO = "0C00";

	public const string PACKAGE_DRIVER_INFO = "0F00";

	public const int SIM_INFO_PACKAGE = 160;

	public const string PACKAGE_OBD_VIN = "F000";

	public const int OBD_VIN_PACKAGE = 168;

	public const string PACKAGE_ALARM = "0700";

	public const string PACKAGE_CODE_ALARM_POWER = "0100";

	public const string PACKAGE_CODE_ALARM_BATTERY = "0200";

	public const string PACKAGE_CODE_ALARM_SOCK = "0300";

	public const string PACKAGE_CODE_ALARM_SPEED = "0400";

	public const string PACKAGE_CODE_ALARM_ALLOW = "0500";

	public const string PACKAGE_CODE_OBD = "4000";

	public const string SERIAL_NUMBER_SKIP = "FFFF";

	public static readonly int ERROR_VALUE = 65535;

	public static readonly string SENSOR_NO_HUB_PREFIX = "3E";

	public static int radiusStop = 100;

	public static int maxSpeed = 150;

	public static int timeResetDriving = 900;

	public static int TIME_CHECK_MOVING = 900;

	public static bool checkTollStations = false;

	public static int MaxTimeHistoryPushGovernment = 2592000;

	public static int TIME_CHECK_PACKAGE_IS_HISTORY = 300;

	public static int HISTORY_IDLE_SECONDS = 900;

	public static int HISTORY_MAX_PACKETS = 1000;

	public static DateTime MINIMUM_ALLOW_DATETIME = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	public static DateTime MAXIMUM_ALLOW_DATETIME = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	public static int TIME_CHECK_STOP { get; set; } = 900;


	public static int TIME_CHECK_SPEED_VIOLATION { get; set; } = 20;


	public static int MAX_ALLOW_DRIVING_CONTINUS_TIME { get; set; } = 14400;


	public static int TIME_THRESHOLD_PACKAGE_IS_HISTORY { get; set; } = 1200;

}
