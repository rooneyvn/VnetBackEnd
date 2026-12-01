using System;
using System.Collections.Generic;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC28DataModel : ReportDataModelAbstract
{
	public class TemperatureData
	{
		public double ADC { get; set; }

		public double Temperature { get; set; }

		public TemperatureData(double adc, Sensor sensor)
		{
			ADC = adc;
			Temperature = MF.GetTemperature(sensor, ADC);
		}
	}

	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string DateTimeSend { get; set; }

	public string DateTimeUpdate { get; set; }

	public string Coordinate { get; set; }

	public double Speed { get; set; }

	public int ElectricLockStatus { get; set; }

	public List<TemperatureData> lstTemperatureData { get; set; } = new List<TemperatureData>();


	public string Address { get; set; }

	public string Link { get; set; } = string.Empty;


	public string LinkChart { get; set; } = string.Empty;


	public BC28DataModel(DeviceInfo device, ZData zdata, int number, List<Sensor> sensors, List<VitriotoLocation> locations)
	{
		No = number;
		LicensePlate = device.NumberPlate;
		DateTimeSend = zdata.timestamp.ToString("dd/MM/yyyy HH:mm:ss");
		DateTimeUpdate = DateTime.UnixEpoch.AddSeconds(zdata.updatetime_utc).AddHours(7.0).ToString("dd/MM/yyyy HH:mm:ss");
		Coordinate = zdata.latitude + "," + zdata.longitude;
		Speed = zdata.speed;
		ElectricLockStatus = ((zdata.input > 0) ? 1 : 0);
		if (sensors != null && sensors.Count > 0)
		{
			foreach (Sensor sensor in sensors)
			{
				int adc = MF.getInput(zdata, sensor.ParameterInput);
				lstTemperatureData.Add(new TemperatureData(adc, sensor));
			}
		}
		Address = AddressLookup.TakeAddress(zdata.latitude, zdata.longitude, locations);
	}
}
