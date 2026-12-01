namespace VNET_AT_Backend.Models.Others;

public class GeofenceModel
{
	public int Id { get; set; }

	public string Name { get; set; }

	public long TimestampStart { get; set; }

	public GeofenceModel Clone()
	{
		return (GeofenceModel)MemberwiseClone();
	}
}
