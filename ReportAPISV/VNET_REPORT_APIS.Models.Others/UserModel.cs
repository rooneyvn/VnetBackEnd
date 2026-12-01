using System;

namespace VNET_REPORT_APIS.Models.Others;

public class UserModel
{
	public long Id { get; set; }

	public string UserName { get; set; } = string.Empty;


	public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Local;


	public long Timestamp { get; set; } = new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds();


	public string BusinessUnit { get; set; } = string.Empty;

}
