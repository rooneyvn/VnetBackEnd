namespace VNET_AT_Backend.Models.Others;

public class UserModel
{
	public long Id { get; set; }

	public string UserName { get; set; } = string.Empty;


	public string Agent { get; set; } = string.Empty;


	public UserModel Clone()
	{
		return (UserModel)MemberwiseClone();
	}
}
