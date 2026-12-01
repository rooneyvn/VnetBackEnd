namespace VNET_AT_Backend.Models.Others;

public class TollStationModel
{
	public int Id { get; set; }

	public string Name { get; set; }

	public TollStationModel Clone()
	{
		return (TollStationModel)MemberwiseClone();
	}
}
