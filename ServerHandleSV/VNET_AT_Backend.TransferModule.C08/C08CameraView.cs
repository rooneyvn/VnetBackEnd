namespace VNET_AT_Backend.TransferModule.C08;

public enum C08CameraView
{
	[BinaryValue("0b00000001")]
	Driver = 1,
	[BinaryValue("0b00000010")]
	PassengerDoor = 2,
	[BinaryValue("0b00000100")]
	PassengerCompartment = 4,
	[BinaryValue("0b00000111")]
	All = 7
}
