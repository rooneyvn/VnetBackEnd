using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.ReportModel;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models;

public class FuelChangeData
{
	public string StartTime { get; set; } = string.Empty;


	public string StartAddress { get; set; } = string.Empty;


	public double StartFuelNumber { get; set; }

	public string EndTime { get; set; } = string.Empty;


	public string EndAddress { get; set; } = string.Empty;


	public double EndFuelNumber { get; set; }

	public double ChangeFuelNumber { get; set; }

	public FuelChangeData(List<ZData> zdatas, Sensor sensor, List<VitriotoLocation> locations)
	{
		Sensor sensor2 = sensor;
		ZData first = zdatas.First();
		ZData last = zdatas.Last();
		StartTime = first.timestamp.ToString("yyyy-MM-dd HH:mm:ss");
		StartAddress = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
		double startFuel = MF.GetFuelByLinearInterpolation(first, sensor2);
		EndTime = last.timestamp.ToString("yyyy-MM-dd HH:mm:ss");
		EndAddress = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
		double endFuel = MF.GetFuelByLinearInterpolation(last, sensor2);
		if (startFuel < endFuel)
		{
			StartFuelNumber = MF.GetFuelByLinearInterpolation(zdatas.MinBy((ZData x) => MF.getInput(x, sensor2.ParameterInput)), sensor2);
			EndFuelNumber = MF.GetFuelByLinearInterpolation(zdatas.MaxBy((ZData x) => MF.getInput(x, sensor2.ParameterInput)), sensor2);
		}
		else
		{
			StartFuelNumber = MF.GetFuelByLinearInterpolation(zdatas.MaxBy((ZData x) => MF.getInput(x, sensor2.ParameterInput)), sensor2);
			EndFuelNumber = MF.GetFuelByLinearInterpolation(zdatas.MinBy((ZData x) => MF.getInput(x, sensor2.ParameterInput)), sensor2);
		}
		ChangeFuelNumber = EndFuelNumber - StartFuelNumber;
	}
}
