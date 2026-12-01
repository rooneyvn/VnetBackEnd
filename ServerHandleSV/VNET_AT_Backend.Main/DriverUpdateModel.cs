using System.Collections.Generic;
using VNET_AT_Backend.Models.DeviceData;

namespace VNET_AT_Backend.Main;

public class DriverUpdateModel
{
	public List<string> driver_lastdata_queries { get; set; } = new List<string>();


	public List<ZDriver> zdrivers { get; set; } = new List<ZDriver>();


	public DriverUpdateModel()
	{
	}

	public DriverUpdateModel(List<string> driver_lastdata_queries, List<ZDriver> zdrivers)
	{
		this.driver_lastdata_queries = driver_lastdata_queries;
		this.zdrivers = zdrivers;
	}
}
