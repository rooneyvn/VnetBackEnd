namespace VNET_REPORT_APIS;

public class Constants
{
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

	public static string api_version = "1.1.0-done-all-report";

	public static string whatnews = "Done all report & release";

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

	public static int MIN_SPEED_FOR_DRIVING = 3;

	public static int MIN_SPEED_FOR_FINISH_FUEL_CHANGE = 0;

	public static double DISTANCE_FOR_DRIVING = 0.1;

	public static int LIMIT_DISTANCE_MOVING_DEFAULT = 500;

	public static string UNKNOWN = "unknown";

	public static int MIN_TIME_COUNT_CHANGE_FUEL = 1800;

	public static int DAY_THRES_FOR_CHECK_LARGE_REQUEST = 30;

	public static double MIN_ERROR_ADC = 2000.0;

	public static int MIN_FOR_LOST_GPS_TOLL_STATION = 900;

	public const int ACCESS_TOKEN_EXPIRY_MINUTES = 1440;

	public static int radiusStop { get; set; } = 100;


	public static int maxSpeed { get; set; } = 150;


	public static int timeResetDriving { get; set; } = 600;


	public static int timeResetDrivingCurrent { get; set; } = 900;


	public static int TIME_CHECK_MOVING { get; set; } = 900;


	public static long TIME_DRIVING_CONTINUE_4H { get; set; } = 14400L;


	public static long TIME_DRIVING_10H { get; set; } = 36000L;


	public static long TIME_DRIVING_48H { get; set; } = 172800L;


	public static int TIME_CHECK_OVER_SPEED { get; set; } = 20;


	public static bool checkTollStations { get; set; } = false;


	public static int MaxTimeHistoryPushGovernment { get; set; } = 2592000;


	public static int TIME_CHECK_STOP { get; set; } = 900;


	public static int TIME_CHECK_LOST_GPRS { get; set; } = 900;


	public static double MAX_ACTUAL_SPEED { get; set; } = 150.0;

}
