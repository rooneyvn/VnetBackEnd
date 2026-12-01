using System.Collections.Generic;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Ultils;

public class Global
{
	public const double A_TEMPERATURE = 0.0834144065529254;

	public static int ALERT = 1;

	public static int Alert_Vihicle = 0;

	public static double ASC_SPEED = 130.0;

	public const double B_TEMPERATURE = -31.6907938850097;

	public static int BAUD_RATE = 115200;

	public static int CollectIp = 0;

	public static string COM = "COM5";

	public static string ConnectionGisString = "";

	public static string ConnectionString = "";

	public static string ConnectionStringForMongoDB = "";

	public static int CONT_DRIVE_STOP = 900;

	public static int CONT_DRIVE_TIME = 240;

	public static bool DEBUG = false;

	public const string DF220_PWR_DOWN = "PWR_DOWN";

	public const string DF220_PWR_ON = "PWR_ON";

	public static int DF720Interval = 30;

	public const string FORMAT_DATETIME = "yyyy-MM-dd HH:mm:ss";

	public static int FRAME_SIZE = 512;

	public static int GET_ADDRESS = 0;

	public static string HostBgtvt = "210.211.102.123";

	public static string HostBgtvt2 = "27.118.27.118";

	public static string IMAGE_LINK = "image/";

	public static string IMAGE_PATH = "D:\\image\\";

	public static int INTERVAL_SMS = 1;

	public static int INTERVAL_TIMER_BY_DATE = 180;

	public static int IntervalRamToDbSecond = 30;

	public static int IntervalUpdateRamSecond = 60;

	public static string IpAddress = "";

	public static string IpVnet = "124.158.5.14";

	public static string IpVnet2 = "118.70.181.186";

	public static int Is_BGTVT = 0;

	public static int Is_Foward_VNet = 0;

	public static int IsUpdateRamLastData = 1;

	public const double KM_KhuNhieu = 0.03;

	public static int LogNMEA = 1;

	public const int MAX_BYTE_RECEIVE = 600;

	public static double MAX_DISTANCE = 250.0;

	public static double MAX_SPEED = 250.0;

	public static int MAX_TIME_ROUTE = 60000;

	public static int MAX_TIME_SEND_LOG = 2880;

	public static double MaxAngleTram = 160.0;

	public static int MaxProcess = 50;

	public static int MaxWaitProcess = 5;

	public static double MIN_DISTANCE = 0.05;

	public static double MIN_SPEED = 3.0;

	public static double MIN_TIME = 1.0;

	public static double MinDistanceTram = 0.0;

	public static int MinWaitProcess = 0;

	public static int Netkeeping = 1;

	public const string NETKEEPING = "NETKEEPING";

	public static uint NetkeepingTimeout = 10u;

	public static int OverSpeedDefault = 80;

	public static string PasswordBgtvt = "f17d38a9ab76";

	public static string PasswordBgtvt2 = "f17d38a9ab76";

	public static string PathEMEI = "";

	public static string PathError = "";

	public static string PathInfo = "";

	public static string PathFake = "";

	public static string PathNotExist = "";

	public static int PICTURE_OVERTIME = 200;

	public static int PICTURE_OVERTIME_SEND = 90;

	public const int Pin_Hours = 20;

	public static string PortBgtvt = "5713";

	public static string PortBgtvt2 = "5672";

	public static string PortVnet = "7001";

	public static string PortVnet2 = "9999";

	public const string PrefixTable = "tbl_";

	public static double RadiusQueryTram = 2.0;

	public static double SECOND_MIN_DISTANCE = 0.1;

	public static double SECOND_MIN_SPEED = 8.0;

	public static double Second1Angle = 120.0;

	public static double SecondDistanceTram = 0.0;

	public static int SEND_SMS = 0;

	public static string SeviceName = "ADAGPS_Service_3555";

	public static double SMS_Money = 500.0;

	public static int TCP_PORT = 4488;

	public static int TIME_GET_COMMAND = -5;

	public static int TimeLostGPRS = 15;

	public static int TimeLostGPRS_DF220_NetKeeping = 20;

	public static int TimeStop = 3;

	public static bool TurnOffEvent = false;

	public static int Use_RAM = 1;

	public static string UserBgtvt = "vnet";

	public static string UserBgtvt2 = "vnet";

	public static bool IsInsertUpdateRoute = true;

	public static bool IsAlert = false;

	public static string RMQAlertRoutingKey = string.Empty;

	public static bool IsZSim = false;

	public static string RMQZSimRoutingKey = string.Empty;

	public static bool IsZData = false;

	public static bool IsGovernment = false;

	public static List<string> QueuesGovernment = new List<string>();

	public static bool IsThirdParty = false;

	public static List<string> QueuesThirdParty = new List<string>();

	public static bool IsZSpeed = false;

	public static bool IsTollStation = false;

	public static string RMQTollStationRoutingKey = string.Empty;

	public static bool IsMongoDBEnabled = true;

	public static int IntervalAlertMaxSpeed => 300;

	public static int IntervalAlertTimeStop => 300;

	public static int IntervalAlertCommon => 300;

	public static int IntervalAlertTemperature => 30;

	public static int IntervalAlertIgnitionStop => 300;

	public static int TimeCheckResetDriving => 900;

	public static Dictionary<string, DeviceInfo> DataFrameDevices { get; set; } = new Dictionary<string, DeviceInfo>();

}
