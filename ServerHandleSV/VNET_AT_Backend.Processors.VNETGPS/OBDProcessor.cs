using System;
using System.Collections.Generic;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.VNETGPS;

public class OBDProcessor
{
	public struct Service
	{
		public string Type { get; set; }

		public PIDModel[] PIDModels { get; set; }

		public Service(string type, PIDModel[] pIDModels)
		{
			Type = type;
			PIDModels = pIDModels;
		}
	}

	public struct PIDModel
	{
		public string Type;

		public int Length;

		public string Content;

		public PIDModel(string Type, int Length, string Content)
		{
			this.Type = Type;
			this.Length = Length;
			this.Content = Content;
		}
	}

	public static Service Service01 = new Service("01", new PIDModel[165]
	{
		new PIDModel("0", 4, ""),
		new PIDModel("1", 4, ""),
		new PIDModel("2", 2, ""),
		new PIDModel("3", 2, ""),
		new PIDModel("4", 1, ""),
		new PIDModel("5", 1, ""),
		new PIDModel("6", 1, ""),
		new PIDModel("7", 1, ""),
		new PIDModel("8", 1, ""),
		new PIDModel("9", 1, ""),
		new PIDModel("0A", 1, ""),
		new PIDModel("0B", 1, ""),
		new PIDModel("0C", 2, ""),
		new PIDModel("0D", 1, ""),
		new PIDModel("0E", 1, ""),
		new PIDModel("0F", 1, ""),
		new PIDModel("10", 2, ""),
		new PIDModel("11", 1, ""),
		new PIDModel("12", 1, ""),
		new PIDModel("13", 1, ""),
		new PIDModel("14", 2, ""),
		new PIDModel("15", 2, ""),
		new PIDModel("16", 2, ""),
		new PIDModel("17", 2, ""),
		new PIDModel("18", 2, ""),
		new PIDModel("19", 2, ""),
		new PIDModel("1A", 2, ""),
		new PIDModel("1B", 2, ""),
		new PIDModel("1C", 1, ""),
		new PIDModel("1D", 1, ""),
		new PIDModel("1E", 1, ""),
		new PIDModel("1F", 2, ""),
		new PIDModel("20", 4, ""),
		new PIDModel("21", 2, ""),
		new PIDModel("22", 2, ""),
		new PIDModel("23", 2, ""),
		new PIDModel("24", 4, ""),
		new PIDModel("25", 4, ""),
		new PIDModel("26", 4, ""),
		new PIDModel("27", 4, ""),
		new PIDModel("28", 4, ""),
		new PIDModel("29", 4, ""),
		new PIDModel("2A", 4, ""),
		new PIDModel("2B", 4, ""),
		new PIDModel("2C", 1, ""),
		new PIDModel("2D", 1, ""),
		new PIDModel("2E", 1, ""),
		new PIDModel("2F", 1, ""),
		new PIDModel("30", 1, ""),
		new PIDModel("31", 2, ""),
		new PIDModel("32", 2, ""),
		new PIDModel("33", 1, ""),
		new PIDModel("34", 4, ""),
		new PIDModel("35", 4, ""),
		new PIDModel("36", 4, ""),
		new PIDModel("37", 4, ""),
		new PIDModel("38", 4, ""),
		new PIDModel("39", 4, ""),
		new PIDModel("3A", 4, ""),
		new PIDModel("3B", 4, ""),
		new PIDModel("3C", 2, ""),
		new PIDModel("3D", 2, ""),
		new PIDModel("3E", 2, ""),
		new PIDModel("3F", 2, ""),
		new PIDModel("40", 4, ""),
		new PIDModel("41", 4, ""),
		new PIDModel("42", 2, ""),
		new PIDModel("43", 2, ""),
		new PIDModel("44", 2, ""),
		new PIDModel("45", 1, ""),
		new PIDModel("46", 1, ""),
		new PIDModel("47", 1, ""),
		new PIDModel("48", 1, ""),
		new PIDModel("49", 1, ""),
		new PIDModel("4A", 1, ""),
		new PIDModel("4B", 1, ""),
		new PIDModel("4C", 1, ""),
		new PIDModel("4D", 2, ""),
		new PIDModel("4E", 2, ""),
		new PIDModel("4F", 4, ""),
		new PIDModel("50", 4, ""),
		new PIDModel("51", 1, ""),
		new PIDModel("52", 1, ""),
		new PIDModel("53", 2, ""),
		new PIDModel("54", 2, ""),
		new PIDModel("55", 2, ""),
		new PIDModel("56", 2, ""),
		new PIDModel("57", 2, ""),
		new PIDModel("58", 2, ""),
		new PIDModel("59", 2, ""),
		new PIDModel("5A", 1, ""),
		new PIDModel("5B", 1, ""),
		new PIDModel("5C", 1, ""),
		new PIDModel("5D", 2, ""),
		new PIDModel("5E", 2, ""),
		new PIDModel("5F", 1, ""),
		new PIDModel("60", 4, ""),
		new PIDModel("61", 1, ""),
		new PIDModel("62", 1, ""),
		new PIDModel("63", 2, ""),
		new PIDModel("64", 5, ""),
		new PIDModel("65", 2, ""),
		new PIDModel("66", 5, ""),
		new PIDModel("67", 3, ""),
		new PIDModel("68", 7, ""),
		new PIDModel("69", 7, ""),
		new PIDModel("6A", 5, ""),
		new PIDModel("6B", 5, ""),
		new PIDModel("6C", 5, ""),
		new PIDModel("6D", 6, ""),
		new PIDModel("6E", 5, ""),
		new PIDModel("6F", 3, ""),
		new PIDModel("70", 9, ""),
		new PIDModel("71", 5, ""),
		new PIDModel("72", 5, ""),
		new PIDModel("73", 5, ""),
		new PIDModel("74", 5, ""),
		new PIDModel("75", 7, ""),
		new PIDModel("76", 7, ""),
		new PIDModel("77", 5, ""),
		new PIDModel("78", 9, ""),
		new PIDModel("79", 9, ""),
		new PIDModel("7A", 7, ""),
		new PIDModel("7B", 7, ""),
		new PIDModel("7C", 9, ""),
		new PIDModel("7D", 1, ""),
		new PIDModel("7E", 1, ""),
		new PIDModel("7F", 13, ""),
		new PIDModel("80", 4, ""),
		new PIDModel("81", 21, ""),
		new PIDModel("82", 21, ""),
		new PIDModel("83", 5, ""),
		new PIDModel("84", 1, ""),
		new PIDModel("85", 10, ""),
		new PIDModel("86", 5, ""),
		new PIDModel("87", 5, ""),
		new PIDModel("88", 13, ""),
		new PIDModel("89", 41, ""),
		new PIDModel("8A", 41, ""),
		new PIDModel("8B", 7, ""),
		new PIDModel("8C", 16, ""),
		new PIDModel("8D", 1, ""),
		new PIDModel("8E", 1, ""),
		new PIDModel("8F", 5, ""),
		new PIDModel("90", 3, ""),
		new PIDModel("91", 5, ""),
		new PIDModel("92", 2, ""),
		new PIDModel("93", 3, ""),
		new PIDModel("94", 12, ""),
		new PIDModel("98", 9, ""),
		new PIDModel("99", 9, ""),
		new PIDModel("9A", 6, ""),
		new PIDModel("9B", 4, ""),
		new PIDModel("9C", 17, ""),
		new PIDModel("9D", 4, ""),
		new PIDModel("9E", 2, ""),
		new PIDModel("9F", 9, ""),
		new PIDModel("A0", 4, ""),
		new PIDModel("A1", 9, ""),
		new PIDModel("A2", 2, ""),
		new PIDModel("A3", 9, ""),
		new PIDModel("A4", 4, ""),
		new PIDModel("A5", 4, ""),
		new PIDModel("A6", 4, ""),
		new PIDModel("C0", 4, "")
	});

	public static Service Service09 = new Service("09", new PIDModel[1]
	{
		new PIDModel("02", 17, "")
	});

	public static bool ProcessAlertOBD(string service, string data, out List<PIDModel> pIDModels)
	{
		bool result = true;
		pIDModels = new List<PIDModel>();
		return service switch
		{
			_ => result, 
		};
	}

	private bool GetListDataByService(Service service, string data)
	{
		bool result = true;
		try
		{
			while (data.Length > 0)
			{
			}
		}
		catch
		{
			result = false;
		}
		return result;
	}

	public List<PIDModel> OBDProcess(string service, string content, int count, ref DeviceInfo device)
	{
		List<PIDModel> pIDModels = new List<PIDModel>();
		pIDModels = GetPIDModels(content, count);
		if (!(service == "01"))
		{
			if (service == "09")
			{
				ProcessService09(pIDModels, ref device);
			}
		}
		else
		{
			ProcessService01(pIDModels, ref device);
		}
		return pIDModels;
	}

	private void ProcessService01(List<PIDModel> pIDModels, ref DeviceInfo device)
	{
		for (int i = 0; i < pIDModels.Count; i++)
		{
			switch (pIDModels[i].Type)
			{
			case "05":
			{
				int value5 = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.engine_coolant_temperature = value5 - 40;
				break;
			}
			case "0A":
			{
				int value0A = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.fuel_pressure = value0A * 3;
				break;
			}
			case "0B":
			{
				int value0B = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.intake_manifold_absolute_pressure = value0B;
				break;
			}
			case "0C":
			{
				int value0C = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.engine_rpm = value0C / 4;
				break;
			}
			case "0D":
			{
				int value0D = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.vehicle_speed = value0D;
				break;
			}
			case "0F":
			{
				int value0F = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.intake_air_temperature = value0F - 40;
				break;
			}
			case "11":
			{
				int value6 = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.throttle_position = 0;
				break;
			}
			case "1F":
			{
				int value1F = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.run_time_since_engine_start = value1F;
				break;
			}
			case "2F":
			{
				int value2F = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.fuel_tank_level = value2F;
				break;
			}
			case "5C":
			{
				int value5C = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.engine_oil_temperature = value5C;
				break;
			}
			case "67":
			{
				int value7 = Convert.ToInt32(pIDModels[i].Content, 16);
				device.Utilities.Obd.engine_coolant_temperature = value7;
				break;
			}
			}
		}
	}

	private void ProcessService09(List<PIDModel> pIDModels, ref DeviceInfo device)
	{
		for (int i = 0; i < pIDModels.Count; i++)
		{
			string type = pIDModels[i].Type;
			if (!(type == "01") && type == "02")
			{
				device.Utilities.Obd.VinNumber = MF.HexToStr(pIDModels[i].Content);
			}
		}
	}

	private List<PIDModel> GetPIDModels(string content, int count)
	{
		List<PIDModel> modules = new List<PIDModel>();
		while (content.Length > 0)
		{
			try
			{
				PIDModel moduleInfo = default(PIDModel);
				moduleInfo.Type = content.Substring(0, 2);
				content = content.Substring(2);
				moduleInfo.Length = Convert.ToInt32(content.Substring(0, 2), 16);
				content = content.Substring(2);
				moduleInfo.Content = content.Substring(0, moduleInfo.Length * 2);
				content = content.Substring(moduleInfo.Content.Length);
				modules.Add(moduleInfo);
			}
			catch
			{
				modules.Clear();
				return modules;
			}
		}
		if (count != modules.Count)
		{
			modules.Clear();
		}
		return modules;
	}

	public OBDProcessor(byte[] data, ref DeviceInfo device)
	{
		string strHex = Convert.ToHexString(data);
		device.AlarmType = 5;
		if (!device.PackageTypes.Contains(Constants.PackageType.OBD))
		{
			device.PackageTypes.Add(Constants.PackageType.OBD);
		}
		string service = strHex.Substring(24, 2);
		int countPID = Convert.ToInt32(strHex.Substring(26, 2), 16);
		string content = strHex.Substring(28, strHex.Length - 40);
		OBDProcess(service, content, countPID, ref device);
		device.Measurement.Input1 = Convert.ToInt32(device.Utilities.Obd.vehicle_speed);
		device.Measurement.Input2 = Convert.ToInt32(device.Utilities.Obd.fuel_tank_level);
		device.Measurement.Input3 = Convert.ToInt32(device.Utilities.Obd.fuel_pressure);
		device.Measurement.Input4 = Convert.ToInt32(device.Utilities.Obd.engine_rpm);
		device.Measurement.Input5 = Convert.ToInt32(device.Utilities.Obd.engine_temperature);
		device.Measurement.Input6 = Convert.ToInt32(device.Utilities.Obd.intake_air_temperature + 40);
		device.Measurement.Input7 = Convert.ToInt32(device.Utilities.Obd.throttle_position);
		device.Measurement.Input8 = Convert.ToInt32(device.Utilities.Obd.run_time_since_engine_start);
		device.Measurement.Input9 = Convert.ToInt32(device.Utilities.Obd.engine_oil_temperature);
		device.Measurement.Input10 = Convert.ToInt32(device.Utilities.Obd.engine_coolant_temperature + 40);
		device.Measurement.Input11 = Convert.ToInt32(device.Utilities.Obd.intake_manifold_absolute_pressure);
	}
}
