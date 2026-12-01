using System;

namespace VNET_AT_Backend.Models.Others;

public class AlertModel
{
	public int TypeOfEventInt;

	public Constants.EventType TypeOfEvent;

	public long UserId;

	public long DeviceId;

	public int IsRead;

	public int IsPushedEmail;

	public int IsPushedSMS;

	public double Latitude;

	public double Longitude;

	public DateTime CreatedAt;

	public int GeofenceId;

	public bool Valid = true;

	public long Timestamp;

	public string Type { get; set; } = string.Empty;


	public string SerialNumber { get; set; } = string.Empty;


	public string Message { get; set; } = string.Empty;


	public string Address { get; set; } = string.Empty;


	public string ExtendedInfo { get; set; } = string.Empty;


	public string DeviceName { get; set; } = string.Empty;


	public string Content { get; set; } = string.Empty;


	public string GeofenceName { get; set; } = string.Empty;


	public long RuleId { get; set; }

	public string PushSetting { get; set; } = string.Empty;


	public int AlertType { get; set; }

	public AlertModel Clone()
	{
		return (AlertModel)MemberwiseClone();
	}
}
