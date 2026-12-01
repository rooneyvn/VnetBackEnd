namespace VNET_AT_Backend.Models.Others;

public class InputState
{
	public int ACC { get; set; }

	public int Door { get; set; }

	public int Ben { get; set; }

	public int Air { get; set; }

	public int Defence { get; set; }

	public int Engine { get; set; }

	public int Power { get; set; }

	public int Buzzer { get; set; }

	public int SOS { get; set; }

	public InputState Clone()
	{
		return (InputState)MemberwiseClone();
	}
}
