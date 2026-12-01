namespace VNET_REPORT_APIS.Models.Others;

public class TemperatureAlertTime
{
	public int SensorId;

	public long RuleId;

	public long Time;

	public TemperatureAlertTime(int id, long ruleId)
	{
		SensorId = id;
		RuleId = ruleId;
	}
}
