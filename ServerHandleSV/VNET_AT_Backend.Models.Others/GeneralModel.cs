namespace VNET_AT_Backend.Models.Others;

public class GeneralModel
{
	public int Satellite { get; set; }

	public int GSMSignal { get; set; }

	public int GsmLevel { get; set; }

	public int Direction { get; set; }

	public int MemoryType { get; set; }

	public int MemoryStatus { get; set; }

	public int Temperature { get; set; }

	public double Uptime { get; set; }

	public Constants.DevStatus Status { get; set; }

	public int BatteryLevel { get; set; }

	public double BatteryVol { get; set; }

	public double BatteryPercent { get; set; }

	public bool BatteryIsCharged { get; set; }

	public int PowerOutStatus { get; set; }

	public int PowerOff { get; set; }

	public double PowerVol { get; set; }

	public int NumOpenDoor { get; set; }

	public int NumOverSpeed { get; set; }

	public int OverSpeed { get; set; }

	public int Input { get; set; }

	public InputState InputObj { get; set; } = new InputState();


	public GeneralModel Clone()
	{
		GeneralModel clone = (GeneralModel)MemberwiseClone();
		clone.InputObj = InputObj.Clone();
		return clone;
	}
}
