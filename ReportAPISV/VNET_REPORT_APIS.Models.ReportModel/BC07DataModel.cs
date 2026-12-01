using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC07DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; } = string.Empty;


	public string VehicleType { get; set; } = string.Empty;


	public string StartLocation { get; set; } = string.Empty;


	public string EndLocation { get; set; } = string.Empty;


	public DateTime StartTime { get; set; }

	public DateTime EndTime { get; set; }

	public TimeSpan OperationDuration { get; set; }

	public double TotalDistance { get; set; }

	public double MaxJourneySpeed { get; set; }

	public double AverageSpeed { get; set; }

	public double StartFuel { get; set; }

	public double EndFuel { get; set; }

	public double FuelConsumptionPer100Km { get; set; }

	public double TotalFuelConsumption { get; set; }

	public TimeSpan TotalStopDuration { get; set; }

	public TimeSpan TotalAirConditionerDuration { get; set; }

	public string RouteLink { get; set; } = string.Empty;


	public BC07DataModel(DeviceInfo device, List<ZData> zdatas, List<Sensor> sensors, List<VitriotoLocation> locations)
	{
		LicensePlate = device.NumberPlate;
		VehicleType = device.TransportType.NameVi;
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			int findex = zdatas.FindIndex((ZData a) => a.speed > 0.0);
			if (findex > 0)
			{
				first = zdatas[findex];
			}
			StartTime = first.timestamp;
			StartLocation = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			int eindex = zdatas.FindLastIndex((ZData a) => a.speed > 0.0);
			if (zdatas.Count > eindex + 1)
			{
				last = zdatas[eindex + 1];
			}
			EndTime = last.timestamp;
			EndLocation = AddressLookup.TakeAddress(last.latitude, last.longitude, locations);
			OperationDuration = last.timestamp - first.timestamp;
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
				double distance = MF.CalcDistance(zdata_next.latitude, zdata_next.longitude, zdata.latitude, zdata.longitude);
				double speed = distance / (difTime.TotalSeconds / 3600.0);
				if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
				{
					TotalDistance += distance * distance_coefficient;
				}
				if (zdata.speed == 0.0)
				{
					TotalStopDuration += difTime;
				}
				if (zdata.input11 == 1)
				{
					TotalAirConditionerDuration += difTime;
				}
			}
			if (sensors.Count > 0)
			{
				StartFuel = MF.GetFuelByLinearInterpolation(first, sensors[0]);
				EndFuel = MF.GetFuelByLinearInterpolation(last, sensors[0]);
				List<FuelChangeData> fuelChanges = FuelUtils.ProcessFuelChangeData(zdatas, sensors[0], locations);
				double startFuel = MF.GetFuelByLinearInterpolation(first, sensors[0]);
				double endFuel = MF.GetFuelByLinearInterpolation(last, sensors[0]);
				totalRefuelAmount = fuelChanges.Where((FuelChangeData x) => x.ChangeFuelNumber > 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				totalDrainFuelAmount = fuelChanges.Where((FuelChangeData x) => x.ChangeFuelNumber < 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				TotalFuelConsumption = startFuel - endFuel + totalRefuelAmount - Math.Abs(totalDrainFuelAmount);
				FuelConsumptionPer100Km = ((TotalFuelConsumption < 0.0) ? 0.0 : (TotalFuelConsumption / TotalDistance * 100.0));
			}
			MaxJourneySpeed = zdatas.Max((ZData a) => a.speed);
			AverageSpeed = TotalDistance / OperationDuration.TotalHours;
			RouteLink = string.Format("/{0}/{1}", device.Id, "vehicleRoute");
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC07DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}

	public BC07DataModel(List<BC07DataModel> listData)
	{
		BC07DataModel first = listData.First();
		BC07DataModel last = listData.Last();
		LicensePlate = first.LicensePlate;
		VehicleType = first.VehicleType;
		StartTime = first.StartTime;
		StartLocation = first.StartLocation;
		EndTime = last.EndTime;
		EndLocation = last.EndLocation;
		long totalTicks = listData.Sum((BC07DataModel x) => x.OperationDuration.Ticks);
		OperationDuration = TimeSpan.FromTicks(totalTicks);
		TotalDistance = listData.Sum((BC07DataModel x) => x.TotalDistance);
		MaxJourneySpeed = listData.Max((BC07DataModel x) => x.MaxJourneySpeed);
		AverageSpeed = TotalDistance / OperationDuration.TotalHours;
		StartFuel = first.StartFuel;
		EndFuel = last.EndFuel;
		TotalFuelConsumption = listData.Sum((BC07DataModel x) => x.TotalFuelConsumption);
		FuelConsumptionPer100Km = listData.Sum((BC07DataModel x) => x.TotalFuelConsumption) / TotalDistance * 100.0;
		TotalStopDuration = TimeSpan.FromTicks(listData.Sum((BC07DataModel x) => x.TotalStopDuration.Ticks));
		TotalAirConditionerDuration = TimeSpan.FromTicks(listData.Sum((BC07DataModel x) => x.TotalAirConditionerDuration.Ticks));
		RouteLink = string.Format("/{0}/{1}", "", "vehicleRoute");
	}
}
