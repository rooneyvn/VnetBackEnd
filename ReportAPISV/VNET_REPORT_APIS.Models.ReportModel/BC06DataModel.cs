using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC06DataModel : ReportDataModelAbstract
{
	public string LicensePlate { get; set; } = string.Empty;


	public string VehicleGroup { get; set; } = string.Empty;


	public string DriverName { get; set; } = string.Empty;


	public string DriverLicenseNumber { get; set; } = string.Empty;


	public string PhoneNumber { get; set; } = string.Empty;


	public DateTime StopStartTime { get; set; }

	public DateTime StopEndTime { get; set; }

	public TimeSpan StopDuration { get; set; }

	public TimeSpan EngineRunningDuration { get; set; }

	public TimeSpan IgnitionUnlockTime { get; set; }

	public TimeSpan AirConditionerRunningDuration { get; set; }

	public double FuelConsumption { get; set; }

	public string Coordinates { get; set; } = string.Empty;


	public string Location { get; set; } = string.Empty;


	public string pathToRoute { get; set; } = string.Empty;


	public BC06DataModel(DeviceInfo device, List<ZData> zdatas, int stop_engine_minute, int stop_air_minute, List<Sensor> sensors, List<VitriotoLocation> locations)
	{
		LicensePlate = device.NumberPlate;
		VehicleGroup = device.Protocol;
		PhoneNumber = device.Driver.PhoneNumber;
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
			dynamic obj = ((first.driver_info == null) ? null : JsonConvert.DeserializeObject<object>(first.driver_info));
			if (obj != null && obj.Name != null)
			{
				DriverName = (string)obj.Name;
			}
			if (obj != null && obj.License != null)
			{
				DriverLicenseNumber = (string)obj.License;
			}
			StopStartTime = first.timestamp;
			StopEndTime = last.timestamp;
			StopDuration = StopEndTime - StopStartTime;
			double fuelAdded = 0.0;
			double fuelUsed = 0.0;
			double totalRefuelAmount = 0.0;
			double totalDrainFuelAmount = 0.0;
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				ZData zdata_next = zdatas[i + 1];
				TimeSpan difTime = zdata_next.timestamp - zdata.timestamp;
				if (zdata.input10 == 1)
				{
					EngineRunningDuration += difTime;
				}
				if (zdata.input11 == 1)
				{
					AirConditionerRunningDuration += difTime;
				}
				if (zdata.input == 1)
				{
					IgnitionUnlockTime += difTime;
				}
			}
			if (sensors.Count > 0)
			{
				List<FuelChangeData> fuelChanges = FuelUtils.ProcessFuelChangeData(zdatas, sensors[0], locations);
				double startFuel = MF.GetFuelByLinearInterpolation(first, sensors[0]);
				double endFuel = MF.GetFuelByLinearInterpolation(last, sensors[0]);
				totalRefuelAmount = fuelChanges.Where((FuelChangeData x) => x.ChangeFuelNumber > 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				totalDrainFuelAmount = fuelChanges.Where((FuelChangeData x) => x.ChangeFuelNumber < 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				FuelConsumption = startFuel - endFuel + totalRefuelAmount - Math.Abs(totalDrainFuelAmount);
			}
			Coordinates = $"{Math.Round(zdatas.First().latitude, 8)}, {Math.Round(zdatas.First().longitude, 8)}";
			Location = AddressLookup.TakeAddress(first.latitude, first.longitude, locations);
			pathToRoute = string.Format("/{0}/{1}", device.Id, "vehicleRoute");
			if (EngineRunningDuration.TotalMinutes < (double)stop_engine_minute)
			{
				setValid(valid: false);
			}
			if (AirConditionerRunningDuration.TotalMinutes < (double)stop_air_minute)
			{
				setValid(valid: false);
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC06DataModel() for deviceId " + device.Id + " error " + ex.Message);
			setValid(valid: false);
		}
	}
}
