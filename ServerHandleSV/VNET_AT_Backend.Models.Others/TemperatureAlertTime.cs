namespace VNET_AT_Backend.Models.Others;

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

	public TemperatureAlertTime Clone()
	{
		return (TemperatureAlertTime)MemberwiseClone();
	}
}
