using System;
using System.Collections.Generic;

namespace VNET_AT_Backend.Connectors;

public class TCTDeviceTracking
{
	public double Temperature { get; set; }

	public List<double>? LstTemperature { get; set; }

	public List<FuelEntity> Fuels { get; set; } = new List<FuelEntity>();


	public int VehicleID { get; set; }

	public bool DoorClosed { get; set; }

	public string VehiclePlate { get; set; } = string.Empty;


	public DateTime UTCTime { get; set; }

	public DateTime LocalTime { get; set; }

	public double Latitude { get; set; }

	public double Longitude { get; set; }

	public int Speed { get; set; }

	public int State { get; set; }

	public int Direction { get; set; }

	public string Address { get; set; } = string.Empty;


	public double TotalKm { get; set; }

	public int MinutesOfDrivingTimeContinuous { get; set; }

	public int MinutesOfDrivingTimeInDay { get; set; }

	public string DriverName { get; set; } = string.Empty;


	public string DriverLicense { get; set; } = string.Empty;


	public string PrivateCode { get; set; } = string.Empty;

}
