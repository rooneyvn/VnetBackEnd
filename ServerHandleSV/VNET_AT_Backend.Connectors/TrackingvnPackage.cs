using System;
using System.Collections.Generic;

namespace VNET_AT_Backend.Connectors;

public class TrackingvnPackage
{
	public string TrackName { get; set; } = string.Empty;


	public string RFID_TAGS { get; set; } = string.Empty;


	public string License { get; set; } = string.Empty;


	public string Driver { get; set; } = string.Empty;


	public List<TrackingvnFuelInfo>? Fuel { get; set; }

	public List<TrackingvnTempInfo>? temps { get; set; }

	public double R { get; set; }

	public List<int>? IS { get; set; }

	public ulong S { get; set; }

	public DateTime T { get; set; }

	public string V { get; set; } = string.Empty;


	public double La { get; set; }

	public double Lo { get; set; }

	public TrackingvnPackage()
	{
		Fuel = new List<TrackingvnFuelInfo>();
		IS = new List<int>();
	}

	public DateTime TakeGmt7Datetime()
	{
		int serverTimezone = (DateTime.Now - DateTime.UtcNow).Hours;
		return T.AddHours(7 - serverTimezone);
	}
}
