using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC24DataChartModel : ReportDataModelAbstract
{
	public string SensorName { get; set; } = string.Empty;


	public long SensorId { get; set; }

	public long DeviceId { get; set; }

	public int FuelMax { get; set; }

	public string Unit { get; set; } = string.Empty;


	public List<BC24DataChart> data { get; set; } = new List<BC24DataChart>();


	public BC24DataChartModel(DeviceInfo device, Sensor sensor, List<ZData> zdatas)
	{
		bool isNullValue = false;
		double currentValue = 0.0;
		SensorName = sensor.Name;
		SensorId = sensor.Id;
		DeviceId = device.Id;
		FuelMax = sensor.MaxValue;
		Unit = sensor.Unit;
		for (int i = 0; i < zdatas.Count; i++)
		{
			ZData zdata = zdatas[i];
			BC24DataChart dataChart = new BC24DataChart(zdata, sensor);
			if (data.Count > 0)
			{
				BC24DataChart last = data.Last();
				if (dataChart.Status != last.Status)
				{
					data.Add(new BC24DataChart(dataChart, last));
				}
			}
			data.Add(dataChart);
			if (dataChart.Value == 0.0 || dataChart.Value == 1.0)
			{
				isNullValue = true;
			}
			else
			{
				currentValue = dataChart.Value;
			}
			if (!isNullValue || !(currentValue > 0.0))
			{
				continue;
			}
			foreach (BC24DataChart item in data)
			{
				if (item.Value == 0.0 || dataChart.Value == 1.0)
				{
					item.Value = currentValue;
				}
			}
			isNullValue = false;
		}
	}
}
