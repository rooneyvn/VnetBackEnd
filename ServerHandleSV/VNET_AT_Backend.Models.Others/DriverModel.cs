using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Serialization;
using MySqlConnector;
using VNET_AT_Backend.Models.DeviceData;
using VNET_AT_Backend.Ultils.Helpers;

namespace VNET_AT_Backend.Models.Others;

public class DriverModel
{
	public string driver_license { get; set; } = string.Empty;


	public string driver_name { get; set; } = string.Empty;


	public long lasttime_driving_utc { get; set; }

	public decimal current_driving_time { get; set; }

	public decimal today_driving_time { get; set; }

	public int is_driving_over4h { get; set; }

	public int today_drivingover4h_no { get; set; }

	public decimal today_drivingover4h_time { get; set; }

	public decimal week_driving_time { get; set; }

	public string rfid_tag { get; set; } = string.Empty;


	public string previous_driver_license { get; set; } = string.Empty;


	public DateTime? last_login_at { get; set; }

	public DateTime? last_logout_at { get; set; }

	[JsonIgnore]
	public bool need_to_update { get; set; }

	[JsonIgnore]
	public List<ZDriver> zdrivers { get; set; } = new List<ZDriver>();


	public DriverModel()
	{
	}

	public DriverModel(string license, string name, string rfid_tag = "")
	{
		driver_license = license;
		driver_name = name;
		this.rfid_tag = rfid_tag;
	}

	public DriverModel(MySqlDataReader data)
	{
		driver_license = data.GetString("driver_license");
		driver_name = (data.IsDBNull(data.GetOrdinal("driver_name")) ? string.Empty : data.GetString("driver_name"));
		lasttime_driving_utc = (data.IsDBNull(data.GetOrdinal("lasttime_driving_utc")) ? 0 : data.GetInt64("lasttime_driving_utc"));
		current_driving_time = (data.IsDBNull(data.GetOrdinal("current_driving_time")) ? 0m : data.GetDecimal("current_driving_time"));
		today_driving_time = (data.IsDBNull(data.GetOrdinal("today_driving_time")) ? 0m : data.GetDecimal("today_driving_time"));
		is_driving_over4h = ((!data.IsDBNull(data.GetOrdinal("is_driving_over4h"))) ? data.GetInt32("is_driving_over4h") : 0);
		today_drivingover4h_no = ((!data.IsDBNull(data.GetOrdinal("today_drivingover4h_no"))) ? data.GetInt32("today_drivingover4h_no") : 0);
		today_drivingover4h_time = (data.IsDBNull(data.GetOrdinal("today_drivingover4h_time")) ? 0m : data.GetDecimal("today_drivingover4h_time"));
		week_driving_time = (data.IsDBNull(data.GetOrdinal("week_driving_time")) ? 0m : data.GetDecimal("week_driving_time"));
		rfid_tag = (data.IsDBNull(data.GetOrdinal("rfid_tag")) ? string.Empty : data.GetString("rfid_tag"));
		previous_driver_license = (data.IsDBNull(data.GetOrdinal("previous_driver_license")) ? string.Empty : data.GetString("previous_driver_license"));
		last_login_at = (data.IsDBNull(data.GetOrdinal("last_login_at")) ? null : new DateTime?(data.GetDateTime("last_login_at")));
		last_logout_at = (data.IsDBNull(data.GetOrdinal("last_logout_at")) ? null : new DateTime?(data.GetDateTime("last_logout_at")));
	}

	public string ToSQLInsertRow()
	{
		string strLastLogin = (last_login_at.HasValue ? ("'" + last_login_at.Value.ToString("yyyy-MM-dd HH:mm:ss") + "'") : "NULL");
		string strLastLogout = (last_logout_at.HasValue ? ("'" + last_logout_at.Value.ToString("yyyy-MM-dd HH:mm:ss") + "'") : "NULL");
		return $"('{driver_license}', '{driver_name}', {lasttime_driving_utc}, {current_driving_time}, {today_driving_time}, {is_driving_over4h}, {today_drivingover4h_no}, {today_drivingover4h_time}, {week_driving_time}, '{rfid_tag}', '{previous_driver_license}', {strLastLogin}, {strLastLogout} )";
	}

	public void ResetSummayToDay()
	{
		today_drivingover4h_time = 0m;
		today_drivingover4h_no = 0;
		today_driving_time = 0m;
	}

	public void ResetSummayWeek()
	{
		week_driving_time = 0m;
	}

	public void ResetCurrentDrivingTime()
	{
		current_driving_time = 0m;
		today_drivingover4h_time = 0m;
	}

	public void CheckAndResetWhileLogin(DateTime current)
	{
		DateTime lastDrivingGMT7 = DateTimeHelper.UnixTimeStampToDateTime(lasttime_driving_utc).AddHours(7.0);
		if (current.ToString("yyyy-MM-dd") != lastDrivingGMT7.ToString("yyyy-MM-dd"))
		{
			ResetSummayToDay();
		}
		Calendar calendar = CultureInfo.CurrentCulture.Calendar;
		int currentWeek = calendar.GetWeekOfYear(current, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
		int previousWeek = calendar.GetWeekOfYear(lastDrivingGMT7, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
		if (currentWeek != previousWeek)
		{
			ResetSummayWeek();
		}
	}

	public DriverModel Clone()
	{
		return new DriverModel
		{
			driver_license = driver_license,
			driver_name = driver_name,
			lasttime_driving_utc = lasttime_driving_utc,
			current_driving_time = current_driving_time,
			today_driving_time = today_driving_time,
			is_driving_over4h = is_driving_over4h,
			today_drivingover4h_no = today_drivingover4h_no,
			today_drivingover4h_time = today_drivingover4h_time,
			week_driving_time = week_driving_time,
			rfid_tag = rfid_tag,
			previous_driver_license = previous_driver_license,
			last_login_at = last_login_at,
			last_logout_at = last_logout_at
		};
	}
}
