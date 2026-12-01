using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using MySqlConnector;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Models.Others;
using VNET_REPORT_APIS.Models.ReportModel;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models;

public class DeviceInfo
{
	public long Id { get; set; }

	public string DevType { get; set; } = string.Empty;


	public string NumberPlate { get; set; } = string.Empty;


	public string NumberPlateProcessed { get; set; } = string.Empty;


	public string Name { get; set; } = string.Empty;


	public string IMEI { get; set; } = string.Empty;


	public string Protocol { get; set; } = string.Empty;


	public string Model { get; set; } = string.Empty;


	public string Simno { get; set; } = string.Empty;


	public string DeviceSimno { get; set; } = string.Empty;


	public string Date { get; set; } = string.Empty;


	public string Time { get; set; } = string.Empty;


	public long DateTimeValue { get; set; }

	public DateTime DateTime { get; set; }

	public long TimestampUTC { get; set; }

	public long UpdateTimeUTC { get; set; }

	public bool Valid { get; set; } = true;


	public bool IsInsertZdata { get; set; }

	public bool IsLog { get; set; }

	public string ManageDepartment { get; set; } = string.Empty;


	public bool NoGPS { get; set; }

	public UserModel User { get; set; } = new UserModel();


	public long UserId { get; set; }

	public ImageModel PhotoInfo { get; set; } = new ImageModel();


	public int AlarmType { get; set; }

	public GeneralModel General { get; set; } = new GeneralModel();


	public GPSModel GPS { get; set; } = new GPSModel();


	public string Address { get; set; } = string.Empty;


	public int SpeedValue { get; set; }

	public DriverModel Driver { get; set; } = new DriverModel();


	public string DriverLicense { get; set; } = string.Empty;


	public MeasurementModel Measurement { get; set; } = new MeasurementModel();


	public SpeedModel Speed { get; set; } = new SpeedModel();


	public string HistorySpeed { get; set; } = string.Empty;


	public UtilitiesModel Utilities { get; set; } = new UtilitiesModel();


	public TransportType TransportType { get; set; } = new TransportType();


	public LastDataModel LastData { get; set; } = new LastDataModel();


	public ConfigModel Config { get; set; } = new ConfigModel();


	public List<AlertModel> Alerts { get; set; } = new List<AlertModel>();


	public AlertSummaryModel AlertSummary { get; set; } = new AlertSummaryModel();


	public int TimestampDeviceConfig { get; set; }

	public string VehicleStatus { get; set; } = string.Empty;


	public string LastPackageCode { get; set; } = string.Empty;


	public TransportTypeQCVN TransportTypeQCVN { get; set; } = new TransportTypeQCVN();


	public Sensor SensorInfo { get; set; } = new Sensor();


	public double ParamDistance { get; set; } = 1.0;


	public double SortOrder { get; set; }

	public DeviceInfo()
	{
	}

	public DeviceInfo(MySqlDataReader data)
	{
		User = new UserModel();
		General = new GeneralModel();
		GPS = new GPSModel();
		Driver = new DriverModel();
		Measurement = new MeasurementModel();
		Speed = new SpeedModel();
		Utilities = new UtilitiesModel();
		TransportType = new TransportType();
		LastData = new LastDataModel();
		Config = new ConfigModel();
		Alerts = new List<AlertModel>();
		AlertSummary = new AlertSummaryModel();
		TransportTypeQCVN = new TransportTypeQCVN();
		try
		{
			Id = Convert.ToInt64(((DbDataReader)(object)data)["id"]);
			Name = (((DbDataReader)(object)data).IsDBNull("devname") ? string.Empty : data.GetString("devname"));
			NumberPlate = (((DbDataReader)(object)data).IsDBNull("vehicle_plate") ? Name : data.GetString("vehicle_plate").Trim());
			IMEI = (((DbDataReader)(object)data).IsDBNull("imei") ? string.Empty : data.GetString("imei"));
			DevType = (((DbDataReader)(object)data).IsDBNull("devtype") ? string.Empty : data.GetString("devtype"));
			Utilities.Obd = new OBDModel();
			Utilities.Obd.VinNumber = (((DbDataReader)(object)data).IsDBNull("vin_no") ? string.Empty : data.GetString("vin_no"));
			Simno = (((DbDataReader)(object)data).IsDBNull("simno") ? string.Empty : data.GetString("simno"));
			ManageDepartment = (((DbDataReader)(object)data).IsDBNull("pro_name") ? string.Empty : data.GetString("pro_name"));
			TransportType.Id = ((!((DbDataReader)(object)data).IsDBNull("cartype")) ? data.GetInt32("cartype") : 0);
			TransportType.NameVi = (((DbDataReader)(object)data).IsDBNull("typenamevi") ? string.Empty : data.GetString("typenamevi"));
			TransportType.NameEn = (((DbDataReader)(object)data).IsDBNull("typenameen") ? string.Empty : data.GetString("typenameen"));
			TransportType.MaxSpeed = (((DbDataReader)(object)data).IsDBNull("limit_speed") ? 150 : ((int)data.GetDouble("limit_speed")));
			TransportType.TollStationType = ((!((DbDataReader)(object)data).IsDBNull("toll_station_type")) ? data.GetInt32("toll_station_type") : 0);
			Driver.PhoneNumber = (((DbDataReader)(object)data).IsDBNull("driverphone") ? string.Empty : data.GetString("driverphone"));
			ParamDistance = (((DbDataReader)(object)data).IsDBNull("param_distance") ? 1.0 : ((data.GetDouble("param_distance") == 0.0) ? 1.0 : data.GetDouble("param_distance")));
			SortOrder = (((DbDataReader)(object)data).IsDBNull("sort_order") ? 0.0 : data.GetDouble("sort_order"));
			string ex2 = (((DbDataReader)(object)data).IsDBNull("extensions") ? "{}" : data.GetString("extensions"));
			if (!string.IsNullOrEmpty(ex2))
			{
				dynamic extensions = JsonConvert.DeserializeObject<object>(ex2);
				Config.MaxSpeed = ((extensions.maxSpeed == null) ? ((object)150) : int.Parse(extensions.maxSpeed.ToString()));
				Config.MinSpeed = ((extensions.minSpeed == null) ? ((object)4) : int.Parse(extensions.minSpeed.ToString()));
				Config.RadiusStop = ((extensions.radiusStop == null) ? ((object)100) : int.Parse(extensions.radiusStop.ToString()));
				int timezoneMinute = 420;
				if (extensions.timeZone != null)
				{
					int.TryParse(extensions.timeZone.ToString(), out timezoneMinute);
				}
				Config.TimeZoneMinute = timezoneMinute;
				if (Config.TimeZoneMinute > 0.0)
				{
					Config.IsTimeZoneConfig = true;
				}
				int isThirdParty = ((extensions.isThirdParty == null) ? ((object)0) : int.Parse(extensions.isThirdParty.ToString()));
				Config.IsThirdParty = isThirdParty == 1;
				Config.TimeoutGprs = ((extensions.timeoutGprs == null) ? ((object)60) : int.Parse(extensions.timeoutGprs.ToString()));
				Config.MinStopDuration = ((extensions.minStopDuration == null) ? ((object)600) : int.Parse(extensions.minStopDuration.ToString()));
			}
			if (!((DbDataReader)(object)data).IsDBNull("using_toll_fee") && data.GetInt32("using_toll_fee") == 1)
			{
				Config.CheckTollStation = true;
			}
			else
			{
				Config.CheckTollStation = false;
			}
			Config.ParamDistance = 1.0;
			string numberplateProcessed = "";
			if (MF.CheckNumberplate(NumberPlate, out numberplateProcessed))
			{
				Config.IsGovernment = true;
				NumberPlateProcessed = numberplateProcessed;
			}
			User.UserName = (((DbDataReader)(object)data).IsDBNull("username") ? string.Empty : data.GetString("username"));
			User.BusinessUnit = (((DbDataReader)(object)data).IsDBNull("business_unit") ? string.Empty : data.GetString("business_unit"));
		}
		catch (Exception ex)
		{
			Program.WriteError("Parse DeviceInfo error with message: " + ex.Message);
			Valid = false;
		}
	}
}
