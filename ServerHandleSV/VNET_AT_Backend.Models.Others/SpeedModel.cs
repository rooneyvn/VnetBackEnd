namespace VNET_AT_Backend.Models.Others;

public class SpeedModel
{
	public double Velocity { get; set; }

	public string HistorySpeed { get; set; } = string.Empty;


	public SpeedModel Clone()
	{
		return (SpeedModel)MemberwiseClone();
	}
}
