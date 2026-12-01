using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC27DataModel
{
	public string SensorName { get; set; }

	public string Unit { get; set; }

	public long SensorId { get; set; }

	public List<BC28DataChart> data { get; set; } = new List<BC28DataChart>();


	public BC27DataModel(List<ZData> zdatas, Sensor sensor)
	{
		SensorName = sensor.Name;
		Unit = sensor.Unit;
		SensorId = sensor.Id;
		bool isErrorValue = false;
		double currentValue = double.MinValue;
		for (int i = 0; i < zdatas.Count; i++)
		{
			ZData zdata = zdatas[i];
			BC28DataChart dataChart = new BC28DataChart(zdata, sensor);
			int adc = MF.getInput(zdata, sensor.ParameterInput);
			if ((double)adc > Constants.MIN_ERROR_ADC || dataChart.Temperature <= 0.0)
			{
				isErrorValue = true;
				dataChart.Temperature = double.MinValue;
			}
			else
			{
				currentValue = dataChart.Temperature;
			}
			if (data.Count > 0)
			{
				BC28DataChart last = data.Last();
				if (dataChart.Status != last.Status)
				{
					data.Add(new BC28DataChart(dataChart, last));
				}
			}
			data.Add(dataChart);
			if (!isErrorValue || currentValue == double.MinValue)
			{
				continue;
			}
			foreach (BC28DataChart item in data)
			{
				if (item.Temperature == double.MinValue)
				{
					item.Temperature = currentValue;
				}
			}
			isErrorValue = false;
		}
	}
}
