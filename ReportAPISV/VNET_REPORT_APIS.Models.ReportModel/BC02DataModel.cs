using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC02DataModel : ReportDataModelAbstract
{
	public long device_id { get; set; }

	public DateTime report_date { get; set; }

	public string VehicleType { get; set; } = string.Empty;


	public string LicensePlate { get; set; } = string.Empty;


	public string Group { get; set; } = string.Empty;


	public string date { get; set; }

	public TimeSpan FromHour { get; set; }

	public TimeSpan ToHour { get; set; }

	public double StartingLiters { get; set; }

	public double EndingLiters { get; set; }

	public TimeSpan OperatingDuration { get; set; }

	public double GpsKm { get; set; }

	public double OdometerKm { get; set; }

	public double FuelConsumptionPer100Km { get; set; }

	public string DepartureAddress { get; set; } = string.Empty;


	public string DestinationAddress { get; set; } = string.Empty;


	public string pathToRoute { get; set; } = string.Empty;


	public BC02DataModel()
	{
	}

	public BC02DataModel(DeviceInfo device, List<ZData> zdatas, List<Sensor> sensors, List<VitriotoLocation> locations)
	{
		device_id = device.Id;
		setValid(valid: true);
		if (zdatas.Count >= 2)
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			report_date = first.timestamp.Date;
			VehicleType = device.TransportType.NameVi;
			LicensePlate = device.NumberPlate;
			Group = "";
			date = first.timestamp.ToString("dd-MM-yyyy");
			FromHour = first.timestamp - first.timestamp.Date;
			ToHour = last.timestamp - last.timestamp.Date;
			OperatingDuration = ToHour - FromHour;
			double fuelAdded = 0.0;
			double fuelUsed = 0.0;
			double totalRefuelAmount = 0.0;
			double totalDrainFuelAmount = 0.0;
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				ZData zdata_next = zdatas[i + 1];
				TimeSpan difTime = zdata_next.timestamp - zdata.timestamp;
				double distance_coefficient = ((zdata.param_distance == 0.0) ? device.ParamDistance : zdata.param_distance);
				double distance = MF.CalcDistance(zdata_next.latitude, zdata_next.longitude, zdata.latitude, zdata.longitude) * distance_coefficient;
				double speed = distance / (difTime.TotalSeconds / 3600.0);
				if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
				{
					GpsKm += distance;
				}
				OdometerKm += 0.0;
			}
			if (sensors.Count > 0)
			{
				StartingLiters = MF.GetFuelByLinearInterpolation(first, sensors[0]);
				EndingLiters = MF.GetFuelByLinearInterpolation(last, sensors[0]);
				List<FuelChangeData> fuelChanges = FuelUtils.ProcessFuelChangeData(zdatas, sensors[0], locations);
				double startFuel = MF.GetFuelByLinearInterpolation(first, sensors[0]);
				double endFuel = MF.GetFuelByLinearInterpolation(last, sensors[0]);
				totalRefuelAmount = fuelChanges.Where((FuelChangeData x) => x.ChangeFuelNumber > 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				totalDrainFuelAmount = fuelChanges.Where((FuelChangeData x) => x.ChangeFuelNumber < 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				double FuelConsumption = startFuel - endFuel + totalRefuelAmount - Math.Abs(totalDrainFuelAmount);
				if (GpsKm > 1.0)
				{
					FuelConsumptionPer100Km = ((FuelConsumption < 0.0) ? 0.0 : (FuelConsumption / GpsKm * 100.0));
				}
			}
			DepartureAddress = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			DestinationAddress = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			pathToRoute = string.Format("/{0}/{1}", device.Id, "vehicleRoute");
		}
		else
		{
			setValid(valid: false);
		}
	}
}
