namespace VNET_AT_Backend.Models.Others;

public enum LoginStatus
{
	RESERVED = 1,
	SOFT_RESET = 2,
	IWD_RESET = 4,
	WWD_RESET = 8,
	LPWRRST_RESET = 16,
	VIN_DISCONNECT = 32,
	ALLV_DISCONNECT = 64,
	DONT_CARE = 255
}
