namespace VNET_AT_Backend.Models.Others;

public class SimStat
{
	public string Sender { get; set; }

	public string SimStatus { get; set; }

	public string Content { get; set; }

	public Constants.SimStatusType SimStatusType { get; set; }

	public SimStat Clone()
	{
		return (SimStat)MemberwiseClone();
	}
}
