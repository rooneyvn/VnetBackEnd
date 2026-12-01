using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.ReportModel;

namespace VNET_REPORT_APIS.Utils;

public class MF
{
	public static void onlySaveLog(string log)
	{
		DateTime now = DateTime.Now;
		File.AppendAllText("logs/" + now.ToString("yyyy-MM-dd") + "-log.txt", "[" + now.ToString("dd/MM/yyyy HH:mm:ss") + "]: " + log + "\r\n");
	}

	public static void saveLog(string log)
	{
		DateTime now = DateTime.Now;
		Console.WriteLine("[" + now.ToString("dd/MM/yyyy HH:mm:ss") + "] " + log);
		File.AppendAllText("logs/" + now.ToString("yyyy-MM-dd") + "-log.txt", "[" + now.ToString("dd/MM/yyyy HH:mm:ss") + "]: " + log + "\r\n");
	}

	public static void writeLine(string log)
	{
		Console.WriteLine("[" + DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + "] " + log);
	}

	public static string MD5Hash(string input)
	{
		StringBuilder hash = new StringBuilder();
		MD5CryptoServiceProvider md5provider = new MD5CryptoServiceProvider();
		byte[] bytes = md5provider.ComputeHash(new UTF8Encoding().GetBytes(input));
		for (int i = 0; i < bytes.Length; i++)
		{
			hash.Append(bytes[i].ToString("x2"));
		}
		return hash.ToString();
	}

	public static string Base64Encode(string plainText)
	{
		byte[] plainTextBytes = Encoding.UTF8.GetBytes(plainText);
		return Convert.ToBase64String(plainTextBytes);
	}

	public static string Base64Decode(string base64EncodedData)
	{
		byte[] base64EncodedBytes = Convert.FromBase64String(base64EncodedData);
		return Encoding.UTF8.GetString(base64EncodedBytes);
	}

	public static decimal GetRandomNumber(decimal maximum, decimal minimum)
	{
		Random random = new Random();
		return (decimal)random.NextDouble() * (maximum - minimum) + minimum;
	}

	public static bool CheckNumberplate(string numberplate, out string numberplateProcessed)
	{
		numberplateProcessed = numberplate;
		if (!string.IsNullOrEmpty(numberplate))
		{
			string regexReplace = "[^a-zA-Z0-9]";
			Regex rgx = new Regex(regexReplace);
			numberplateProcessed = rgx.Replace(numberplate, "").ToUpper();
			string regex = "^[0-9]{2}[A-Z]{1,2}[0-9]{4,5}$";
			return Regex.Match(numberplateProcessed, regex, RegexOptions.IgnoreCase).Success;
		}
		return false;
	}

	public static double CalcDistance(double Lat1, double Long1, double Lat2, double Long2)
	{
		double minValue = double.MinValue;
		double d = Lat1 * (Math.PI / 180.0);
		double num3 = Long1 * (Math.PI / 180.0);
		double num4 = Lat2 * (Math.PI / 180.0);
		double num5 = Long2 * (Math.PI / 180.0);
		double num6 = num5 - num3;
		double num7 = num4 - d;
		double num8 = Math.Pow(Math.Sin(num7 / 2.0), 2.0) + Math.Cos(d) * Math.Cos(num4) * Math.Pow(Math.Sin(num6 / 2.0), 2.0);
		double num9 = 2.0 * Math.Atan2(Math.Sqrt(num8), Math.Sqrt(1.0 - num8));
		minValue = 6376.5 * num9;
		if (minValue < 0.0)
		{
			minValue = 0.0;
		}
		return minValue;
	}

	public static double CalcBearing(double lat1, double lon1, double lat2, double lon2)
	{
		double dLon = (lon2 - lon1) * Math.PI / 180.0;
		double lat1Rad = lat1 * Math.PI / 180.0;
		double lat2Rad = lat2 * Math.PI / 180.0;
		double y = Math.Sin(dLon) * Math.Cos(lat2Rad);
		double x = Math.Cos(lat1Rad) * Math.Sin(lat2Rad) - Math.Sin(lat1Rad) * Math.Cos(lat2Rad) * Math.Cos(dLon);
		return (Math.Atan2(y, x) * 180.0 / Math.PI + 360.0) % 360.0;
	}

	public static double CalFuellevel(ZData zdata)
	{
		if (zdata.input5 > 0)
		{
			return (double)zdata.input5 / 10.0;
		}
		if (zdata.input8 > 0)
		{
			return (double)zdata.input8 / 10.0;
		}
		if (zdata.input15 > 0)
		{
			return (double)zdata.input15 / 10.0;
		}
		return 0.0;
	}

	public static double CalFuelConsumtion(double startFuelLevel, double endFuelLevel, double fuelAdded, double fuelUsed)
	{
		return startFuelLevel + fuelAdded - (endFuelLevel + fuelUsed);
	}

	public static double GetADCTemperature(ZData zdata)
	{
		if (zdata.input1 >= 100)
		{
			return zdata.input1;
		}
		if (zdata.input2 >= 100)
		{
			return zdata.input2;
		}
		if (zdata.input3 >= 100)
		{
			return zdata.input3;
		}
		if (zdata.input7 >= 100)
		{
			return zdata.input7;
		}
		if (zdata.input1 > 2)
		{
			return CalcADC(zdata.input1);
		}
		if (zdata.input2 > 2)
		{
			return CalcADC(zdata.input2);
		}
		if (zdata.input3 > 2)
		{
			return CalcADC(zdata.input3);
		}
		if (zdata.input7 > 2)
		{
			return CalcADC(zdata.input7);
		}
		return 0.0;
	}

	private static double CalcADC(double input)
	{
		return input * 10.0 + 550.0;
	}

	public static double GetTemperature(Sensor sensor, double ADC)
	{
		string formula = sensor.Formula;
		string realExpr = formula.Replace("[value]", ADC.ToString());
		double result = (double)new DataTable().Compute(realExpr, null);
		return Math.Round(result, sensor.Round, MidpointRounding.AwayFromZero);
	}

	private static double CalcTemperature(int input)
	{
		return (double)(Math.Abs(input) - 550) / 10.0;
	}

	public static double CalcTotalDistance(List<ZData> zdatas)
	{
		if (zdatas.Count > 1)
		{
			double totalDistance = 0.0;
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				totalDistance += CalcDistance(zdatas[i].latitude, zdatas[i].longitude, zdatas[i + 1].latitude, zdatas[i + 1].longitude);
			}
			return totalDistance;
		}
		return 0.0;
	}

	public static double CalcTotalDistance(List<ZData> zdatas, double deviceParamDistance, bool isDelete = false)
	{
		if (zdatas.Count > 1)
		{
			double totalDistance = 0.0;
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				ZData zdata_next = zdatas[i + 1];
				double distance_coefficient = (isDelete ? deviceParamDistance : ((zdata.param_distance == 0.0) ? deviceParamDistance : zdata.param_distance));
				double distance = CalcDistance(zdatas[i].latitude, zdatas[i].longitude, zdatas[i + 1].latitude, zdatas[i + 1].longitude);
				TimeSpan difTime = zdata_next.timestamp - zdata.timestamp;
				double speed = distance / (difTime.TotalSeconds / 3600.0);
				if (zdata.satellites != 0 && zdata.satellites != 255 && !(difTime > TimeSpan.FromMinutes(15.0)) && speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
				{
					totalDistance += distance * distance_coefficient;
				}
			}
			return totalDistance;
		}
		return 0.0;
	}

	public static string ParseHistorySpeed(string history)
	{
		if (string.IsNullOrEmpty(history))
		{
			return string.Empty;
		}
		if (history.Contains("0x"))
		{
			int speed0_count;
			bool status = int.TryParse(history.Replace("0x", ""), out speed0_count);
			List<int> speeds = new List<int>(new int[speed0_count]);
			return string.Join(",", speeds);
		}
		return history;
	}

	public static double GetFuelByLinearInterpolation(ZData zdata, Sensor sensor)
	{
		try
		{
			string calibration = sensor.Formula;
			double valueField = getInput(zdata, sensor.ParameterInput);
			if (string.IsNullOrWhiteSpace(calibration))
			{
				return valueField;
			}
			string[] pairs = calibration.Trim().Split(';');
			List<double> xList = new List<double>();
			List<double> yList = new List<double>();
			string[] array = pairs;
			foreach (string pair in array)
			{
				string[] parts = pair.Split(',');
				if (parts.Length == 2)
				{
					double x = double.Parse(parts[0].Trim());
					double y = double.Parse(parts[1].Trim());
					xList.Add(x);
					yList.Add(y);
				}
			}
			if (xList.Count < 2)
			{
				return 0.0;
			}
			for (int i = 0; i < xList.Count - 1; i++)
			{
				double x2 = xList[i];
				double x3 = xList[i + 1];
				double y2 = yList[i];
				double y3 = yList[i + 1];
				if (valueField >= x2 && valueField <= x3 && valueField >= x2 && valueField <= x3)
				{
					return Math.Round(y2 + (y3 - y2) / (x3 - x2) * (valueField - x2), sensor.Round, MidpointRounding.AwayFromZero);
				}
			}
			if (valueField < xList[0])
			{
				return Math.Round(yList[0], sensor.Round, MidpointRounding.AwayFromZero);
			}
			if (valueField > xList[xList.Count - 1])
			{
				return Math.Round(yList[yList.Count - 1], sensor.Round, MidpointRounding.AwayFromZero);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Lỗi khi nội suy tuyến tính từ calibration: " + ex.Message);
		}
		return 0.0;
	}

	public static int getInput(ZData zData, string parameterName)
	{
		return parameterName switch
		{
			"input1" => zData.input1, 
			"input2" => zData.input2, 
			"input3" => zData.input3, 
			"input4" => zData.input4, 
			"input5" => zData.input5, 
			"input6" => zData.input6, 
			"input7" => zData.input7, 
			"input8" => zData.input8, 
			"input9" => zData.input9, 
			"input10" => zData.input10, 
			"input11" => zData.input11, 
			"input12" => zData.input12, 
			"input13" => zData.input13, 
			"input14" => zData.input14, 
			"input15" => zData.input15, 
			_ => 1, 
		};
	}

	public static void setInput(ZData zData, ZData input, string parameterName)
	{
		if (parameterName == null)
		{
			return;
		}
		switch (parameterName.Length)
		{
		case 6:
			switch (parameterName[5])
			{
			case '1':
				if (parameterName == "input1")
				{
					zData.input1 = input.input1;
				}
				break;
			case '2':
				if (parameterName == "input2")
				{
					zData.input2 = input.input2;
				}
				break;
			case '3':
				if (parameterName == "input3")
				{
					zData.input3 = input.input3;
				}
				break;
			case '4':
				if (parameterName == "input4")
				{
					zData.input4 = input.input4;
				}
				break;
			case '5':
				if (parameterName == "input5")
				{
					zData.input5 = input.input5;
				}
				break;
			case '6':
				if (parameterName == "input6")
				{
					zData.input6 = input.input6;
				}
				break;
			case '7':
				if (parameterName == "input7")
				{
					zData.input7 = input.input7;
				}
				break;
			case '8':
				if (parameterName == "input8")
				{
					zData.input8 = input.input8;
				}
				break;
			case '9':
				if (parameterName == "input9")
				{
					zData.input9 = input.input9;
				}
				break;
			}
			break;
		case 7:
			switch (parameterName[6])
			{
			case '0':
				if (parameterName == "input10")
				{
					zData.input10 = input.input10;
				}
				break;
			case '1':
				if (parameterName == "input11")
				{
					zData.input11 = input.input11;
				}
				break;
			case '2':
				if (parameterName == "input12")
				{
					zData.input12 = input.input12;
				}
				break;
			case '3':
				if (parameterName == "input13")
				{
					zData.input13 = input.input13;
				}
				break;
			case '4':
				if (parameterName == "input14")
				{
					zData.input14 = input.input14;
				}
				break;
			case '5':
				if (parameterName == "input15")
				{
					zData.input15 = input.input15;
				}
				break;
			}
			break;
		}
	}
}
