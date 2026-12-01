namespace VNET_AT_Backend.Models.Others;

public class ConfigModel
{
	public bool IsDebug { get; set; }

	public bool IsGovernment { get; set; }

	public long GovernmentId { get; set; }

	public int Timeout { get; set; }

	public double ParamDistance { get; set; }

	public int RadiusStop { get; set; }

	public int MaxSpeed { get; set; }

	public bool CheckTollStation { get; set; }

	public double DistanceCoefficient { get; set; }

	public int MinSpeed { get; set; }

	public double TimeZoneMinute { get; set; }

	public bool IsTimeZoneConfig { get; set; }

	public bool IsThirdParty { get; set; }

	public int TimeoutGprs { get; set; }

	public int MinStopDuration { get; set; }

	public ConfigModel()
	{
	}

	public ConfigModel(byte[] data)
	{
	}

	public ConfigModel Clone()
	{
		return (ConfigModel)MemberwiseClone();
	}
}
