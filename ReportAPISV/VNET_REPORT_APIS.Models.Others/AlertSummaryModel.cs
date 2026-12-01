using System.Collections.Generic;

namespace VNET_REPORT_APIS.Models.Others;

public class AlertSummaryModel
{
	public long TimeCheckedMaxSpeed { get; set; }

	public long TimeCheckStopping { get; set; }

	public long TimeCheckExternalHigh { get; set; }

	public long TimeCheckExternalLow { get; set; }

	public long TimeCheckBatteryLow { get; set; }

	public long TimeCheckBatteryHight { get; set; }

	public long DoorOpen { get; set; }

	public long DoorClose { get; set; }

	public long Moving { get; set; }

	public long Ignition { get; set; }

	public long IgnitionStop { get; set; }

	public List<TemperatureAlertTime> Temperatures { get; set; } = new List<TemperatureAlertTime>();

}
