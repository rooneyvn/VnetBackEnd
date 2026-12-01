using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace VNET_REPORT_APIS.Models.ReportModel;

public abstract class ReportDataModelAbstract
{
	private bool isValid { get; set; } = true;


	public bool getValid()
	{
		return isValid;
	}

	public void setValid(bool valid)
	{
		isValid = valid;
	}

	public virtual List<string> ConvertPropertiesToStringList()
	{
		List<string> propertyValues = new List<string>();
		PropertyInfo[] properties = GetType().GetProperties();
		PropertyInfo[] array = properties;
		foreach (PropertyInfo property in array)
		{
			if (property.Name == "device_id" || property.Name == "report_date" || property.Name == "report_timestamp")
			{
				continue;
			}
			string pName = property.Name;
			object value = property.GetValue(this);
			if (value == null)
			{
				string stringValue7 = "";
				propertyValues.Add(stringValue7);
			}
			else if (value.GetType() == typeof(List<TripInfo>))
			{
				List<TripInfo> tripInfos = (List<TripInfo>)value;
				List<string> strTripInfos = tripInfos.Select((TripInfo a) => a.ToString()).ToList();
				string stringValue6 = string.Join(" -> ", strTripInfos);
				propertyValues.Add(stringValue6);
			}
			else if (value.GetType() == typeof(DateTime))
			{
				string stringValue5 = ((DateTime)value).ToString("dd-MM-yyyy HH:mm:ss");
				propertyValues.Add(stringValue5);
			}
			else if (value.GetType() == typeof(decimal))
			{
				string stringValue4 = Math.Round((decimal)value, 2).ToString("G", CultureInfo.InvariantCulture);
				propertyValues.Add(stringValue4);
			}
			else if (value.GetType() == typeof(double))
			{
				string stringValue3 = Math.Round((double)value, 2).ToString("G", CultureInfo.InvariantCulture);
				propertyValues.Add(stringValue3);
			}
			else if (value.GetType() == typeof(long))
			{
				string stringValue2 = ((long)value).ToString("G", CultureInfo.InvariantCulture);
				propertyValues.Add(stringValue2);
			}
			else if (value.GetType() == typeof(List<BC28DataModel.TemperatureData>))
			{
				List<BC28DataModel.TemperatureData> x = (List<BC28DataModel.TemperatureData>)value;
				if (x.Count == 0)
				{
					propertyValues.Add("");
					propertyValues.Add("");
				}
				foreach (BC28DataModel.TemperatureData temperatureData in x)
				{
					string stringADC = temperatureData.ADC.ToString("G", CultureInfo.InvariantCulture);
					propertyValues.Add(stringADC);
					string stringTemp = temperatureData.Temperature.ToString("G", CultureInfo.InvariantCulture);
					propertyValues.Add(stringTemp);
				}
			}
			else
			{
				string stringValue = ((value != null) ? value.ToString() : "null");
				propertyValues.Add(stringValue);
			}
		}
		return propertyValues;
	}
}
