using System;

namespace VNET_AT_Backend.Models.DeviceData;

public class ZSim
{
	public long device_id { get; set; }

	public string device_imei { get; set; }

	public string simno { get; set; }

	public string sender { get; set; }

	public Constants.SimStatusType status_type { get; set; }

	public string sim_status { get; set; }

	public string content { get; set; }

	public long timestamp { get; set; } = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();


	public long timestamp_update { get; set; }

	public ZSim(DeviceInfo package)
	{
		device_id = package.Id;
		device_imei = package.IMEI;
		simno = package.Simno;
		sender = package.Utilities.SimStatus.Sender;
		timestamp = package.TimestampUTC;
		sim_status = package.Utilities.SimStatus.SimStatus;
		status_type = package.Utilities.SimStatus.SimStatusType;
		content = package.Utilities.SimStatus.Content;
	}

	public string ToUpdateSimStatusQuery()
	{
		string table_name = "tbl_device_send_ipport";
		return string.Format("UPDATE `{0}` SET devid = {1}, sim_status = '{2}', updated_at = '{3}' WHERE imei = '{4}'", table_name, device_id, sim_status, DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"), device_imei);
	}
}
