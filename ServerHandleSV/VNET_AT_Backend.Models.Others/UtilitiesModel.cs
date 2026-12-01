namespace VNET_AT_Backend.Models.Others;

public class UtilitiesModel
{
	public string U_ID { get; set; }

	public SimStat SimStatus { get; set; } = new SimStat();


	public OBDModel Obd { get; set; } = new OBDModel();


	public UtilitiesModel Clone()
	{
		UtilitiesModel clone = (UtilitiesModel)MemberwiseClone();
		clone.SimStatus = SimStatus.Clone();
		clone.Obd = Obd.Clone();
		return clone;
	}
}
