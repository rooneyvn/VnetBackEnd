using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC24DataChart
{
	public long TimestampUtc { get; set; }

	public double Value { get; set; }

	public string Unit { get; set; } = string.Empty;


	public int Status { get; set; }

	public double Speed { get; set; }

	public BC24DataChart(ZData zdata, Sensor sensor)
	{
		TimestampUtc = zdata.timestamp_utc;
		double valueField = MF.getInput(zdata, sensor.ParameterInput);
		if (valueField == 0.0)
		{
			Value = 0.0;
		}
		else
		{
			Value = MF.GetFuelByLinearInterpolation(zdata, sensor);
		}
		Unit = sensor.Unit;
		Status = DeviceUtils.GetStatus(zdata);
		Speed = zdata.speed;
	}

	public BC24DataChart(BC24DataChart data, BC24DataChart last)
	{
		TimestampUtc = data.TimestampUtc;
		Value = data.Value;
		Speed = data.Speed;
		Status = last.Status;
	}
}
