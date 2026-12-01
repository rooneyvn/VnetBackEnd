using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC28DataChart
{
	public long TimestampUtc { get; set; }

	public double Temperature { get; set; }

	public int Status { get; set; }

	public double Speed { get; set; }

	public string Unit { get; set; }

	public BC28DataChart(ZData zdata, Sensor sensor)
	{
		TimestampUtc = zdata.timestamp_utc;
		Temperature = MF.GetTemperature(sensor, MF.getInput(zdata, sensor.ParameterInput));
		Status = DeviceUtils.GetStatus(zdata);
		Speed = zdata.speed;
		Unit = sensor.Unit;
	}

	public BC28DataChart(BC28DataChart data, BC28DataChart last)
	{
		TimestampUtc = data.TimestampUtc;
		Temperature = data.Temperature;
		Speed = data.Speed;
		Status = last.Status;
		Unit = data.Unit;
	}
}
