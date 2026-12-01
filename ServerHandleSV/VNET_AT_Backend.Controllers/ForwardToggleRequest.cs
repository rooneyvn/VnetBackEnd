namespace VNET_AT_Backend.Controllers;

public class ForwardToggleRequest
{
	public string route { get; set; } = string.Empty;


	public bool enabled { get; set; }
}
