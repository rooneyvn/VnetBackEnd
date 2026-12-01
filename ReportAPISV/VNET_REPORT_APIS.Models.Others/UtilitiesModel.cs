namespace VNET_REPORT_APIS.Models.Others;

public class UtilitiesModel
{
	public string U_ID { get; set; }

	public SimStat SimStatus { get; set; } = new SimStat();


	public OBDModel Obd { get; set; } = new OBDModel();

}
