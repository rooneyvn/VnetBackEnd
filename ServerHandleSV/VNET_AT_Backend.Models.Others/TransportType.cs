namespace VNET_AT_Backend.Models.Others;

public class TransportType
{
	public int Id { get; set; }

	public int MaxSpeed { get; set; }

	public string Code { get; set; } = string.Empty;


	public TransportType Clone()
	{
		return (TransportType)MemberwiseClone();
	}
}
