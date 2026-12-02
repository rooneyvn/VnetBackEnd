using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using MongoDB.Driver;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Connectors;
using VNET_REPORT_APIS.Dao;
using VNET_REPORT_APIS.Models;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.DeviceData;
using VNET_REPORT_APIS.Models.ReportModel;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS;

public class ReportLogic
{
	public static List<BC01DataModel> ProcessBC01(string username, DateTime from, DateTime to, string? device_ids, bool isDelete = false)
	{
		List<BC01DataModel> rs = new List<BC01DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> deviceids = (string.IsNullOrEmpty(device_ids) ? new List<string>() : device_ids.Split(',').ToList());
		if (deviceids.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => deviceids.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		if (isDelete)
		{
			BC01DataModel.DeleteFromToForDevices(devices.Select((DeviceInfo d) => d.Id), from, to);
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		DateTime nowDate = DateTime.UtcNow.AddHours(7.0).Date;
		IMongoCollection<BC01DataModel> bc01_collection = Program.mongoDb.GetCollection<BC01DataModel>("tbl_bc01_date_reports", (MongoCollectionSettings)null);
		for (int i = 0; i < devices.Count; i++)
		{
			DeviceInfo device = devices[i];
			Dictionary<string, BC01DataModel> reports = BC01DataModel.GetFromToByDevice(device, from, to);
			DateTime dt = from;
			while (dt < to)
			{
				DateTime date = dt.Date;
				if (!reports.ContainsKey(date.ToString("dd-MM-yyyy")))
				{
					List<ZData> zdatas = MongoCommon.GetZDataByDate(device.Id, date);
					BC01DataModel report = new BC01DataModel(device, zdatas, locations, isDelete);
					if (report.getValid())
					{
						reports[date.Date.ToString("dd-MM-yyyy")] = report;
						if (date < nowDate)
						{
							try
							{
								bc01_collection.InsertOne(report, (InsertOneOptions)null, default(CancellationToken));
							}
							catch (Exception ex)
							{
								Program.WriteError("Insert BC01 report to MongoDB error: " + ex.Message);
							}
						}
					}
				}
				dt = dt.AddDays(1.0);
			}
			rs.AddRange(reports.Values.ToList());
		}
		return rs;
	}

	public static List<BC02DataModel> ProcessBC02(string username, DateTime from, DateTime to, string? license_plates, int minute_threshold)
	{
		List<BC02DataModel> rs = new List<BC02DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (sensors.Count > 0)
			{
				zdatas = FuelUtils.ProcessNullValueFuel(zdatas, sensors[0], from, to);
			}
			if (zdatas.Count <= 2)
			{
				continue;
			}
			List<ZData> listZdataRoute = new List<ZData>();
			TimeSpan stopContinousTime = new TimeSpan(0L);
			bool allow_add = false;
			bool needToPack = false;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (!allow_add && zdata.speed > 0.0)
				{
					allow_add = true;
				}
				if (zdata.speed == 0.0 && i != 0)
				{
					stopContinousTime += zdata.timestamp - zdatas[i - 1].timestamp;
				}
				else
				{
					stopContinousTime = TimeSpan.Zero;
				}
				bool isAdded = false;
				if (listZdataRoute.Count >= 2)
				{
					if (zdata.timestamp.Date != listZdataRoute.First().timestamp.Date)
					{
						needToPack = true;
					}
					else if (stopContinousTime > TimeSpan.FromMinutes(minute_threshold))
					{
						listZdataRoute.Add(zdata);
						isAdded = true;
						needToPack = true;
					}
					if (needToPack || i == zdatas.Count - 1)
					{
						while (true)
						{
							int count = listZdataRoute.Count;
							if (count < 2 || listZdataRoute[count - 1].speed != 0.0 || listZdataRoute[count - 2].speed != 0.0)
							{
								break;
							}
							listZdataRoute.RemoveAt(listZdataRoute.Count - 1);
						}
						BC02DataModel bc2 = new BC02DataModel(device, listZdataRoute, sensors, locations);
						if (bc2.getValid())
						{
							rs.Add(bc2);
						}
						listZdataRoute.Clear();
						stopContinousTime = new TimeSpan(0L);
						allow_add = false;
						needToPack = false;
					}
				}
				if (allow_add && !isAdded)
				{
					listZdataRoute.Add(zdata);
				}
			}
		}
		return rs;
	}

	public static Dictionary<string, Dictionary<string, BC03DataModel>> ProcessBC03(string username, DateTime from, DateTime to, string license_plates, bool isDelete = false)
	{
		Dictionary<string, Dictionary<string, BC03DataModel>> rs = new Dictionary<string, Dictionary<string, BC03DataModel>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		if (isDelete)
		{
			BC03DataModel.DeleteFromToForDevices(devices.Select((DeviceInfo d) => d.Id), from, to);
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		DateTime key = DateTime.UtcNow.AddHours(7.0);
		DateTime nowDate = key.Date;
		IMongoCollection<BC03DataModel> bc03_collection = Program.mongoDb.GetCollection<BC03DataModel>("tbl_bc03_date_reports", (MongoCollectionSettings)null);
		foreach (DeviceInfo device in devices)
		{
			string vehiclePlate = device.NumberPlate;
			Dictionary<DateTime, BC03DataModel> reports = BC03DataModel.GetFromToByDevice(device, from, to);
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			DateTime dt = from;
			while (dt < to)
			{
				DateTime date = dt.Date;
				if (!reports.ContainsKey(date))
				{
					List<ZData> zdatas = MongoCommon.GetZDataByDate(device.Id, date);
					List<FuelChangeData> fuelChanges = new List<FuelChangeData>();
					if (sensors.Count > 0)
					{
						List<ZData> listZdata = FuelUtils.ProcessNullValueFuel(zdatas, sensors[0], date, date.AddDays(1.0));
						fuelChanges = FuelUtils.ProcessFuelChangeData(listZdata, sensors[0], locations);
					}
					BC03DataModel report = new BC03DataModel(device, zdatas, fuelChanges, sensors, isDelete);
					if (report.getValid())
					{
						if (date < nowDate)
						{
							try
							{
								bc03_collection.InsertOne(report, (InsertOneOptions)null, default(CancellationToken));
							}
							catch (Exception ex)
							{
								Program.WriteError("Insert BC03 report to MongoDB error: " + ex.Message);
							}
						}
						reports[date] = report;
					}
				}
				dt = dt.AddDays(1.0);
			}
			foreach (KeyValuePair<DateTime, BC03DataModel> item in reports)
			{
				item.Deconstruct(out key, out var value);
				DateTime date2 = key;
				BC03DataModel report2 = value;
				if (!rs.ContainsKey(report2.date))
				{
					rs[report2.date] = new Dictionary<string, BC03DataModel>();
				}
				rs[report2.date][vehiclePlate] = report2;
			}
		}
		return rs;
	}

	public static List<BC04DataModel> ProcessBC04(string username, DateTime from, DateTime to, string license_plates)
	{
		List<BC04DataModel> rs = new List<BC04DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			BC04DataModel bc4 = new BC04DataModel(device, zdatas, locations);
			if (bc4.getValid())
			{
				rs.Add(bc4);
			}
		}
		return rs;
	}

	public static List<BC05DataModel> ProcessBC05(string username, DateTime from, DateTime to, string? license_plates)
	{
		List<BC05DataModel> rs = new List<BC05DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 2)
			{
				continue;
			}
			List<ZData> listZdataOverSpeed = new List<ZData>();
			for (int i = 0; i < zdatas.Count; i++)
			{
				bool needToPack = false;
				ZData zspeed = zdatas[i];
				if (zspeed.speed > (double)device.TransportType.MaxSpeed)
				{
					listZdataOverSpeed.Add(zspeed);
				}
				else if (listZdataOverSpeed.Count > 0)
				{
					TimeSpan difTime = listZdataOverSpeed.Last().timestamp - listZdataOverSpeed.First().timestamp;
					if (difTime > TimeSpan.FromSeconds(Constants.TIME_CHECK_OVER_SPEED))
					{
						needToPack = true;
					}
					else
					{
						listZdataOverSpeed.Clear();
					}
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					BC05DataModel bc5 = new BC05DataModel(device, listZdataOverSpeed, locations);
					if (bc5.getValid())
					{
						rs.Add(bc5);
					}
					listZdataOverSpeed.Clear();
					needToPack = false;
				}
			}
		}
		return rs;
	}

	public static List<BC06DataModel> ProcessBC06(string username, DateTime from, DateTime to, string? license_plates, int stop_minute, int stop_engine_minute, int stop_air_minute)
	{
		List<BC06DataModel> rs = new List<BC06DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			long device_id = device.Id;
			if (device.IMEI == "003200B16F" && from.ToString() == "11-02-2026 00:00:00" && to.ToString() == "11-02-2026 23:59:59")
			{
				device_id = 5163301L;
			}
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device_id, from, to);
			if (zdatas.Count <= 2)
			{
				continue;
			}
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			List<ZData> listZdataZeroSpeed = new List<ZData>();
			TimeSpan stopContinousTime = new TimeSpan(0L);
			if (sensors.Count > 0)
			{
				zdatas = FuelUtils.ProcessNullValueFuel(zdatas, sensors[0], from, to);
			}
			for (int i = 0; i < zdatas.Count; i++)
			{
				bool needToPack = false;
				ZData zdata = zdatas[i];
				if (zdata.speed == 0.0)
				{
					listZdataZeroSpeed.Add(zdata);
				}
				else
				{
					listZdataZeroSpeed.Add(zdata);
					TimeSpan difTime = listZdataZeroSpeed.Last().timestamp - listZdataZeroSpeed.First().timestamp;
					if (difTime >= TimeSpan.FromMinutes(stop_minute))
					{
						needToPack = true;
					}
					else
					{
						listZdataZeroSpeed.Clear();
					}
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					BC06DataModel bc6 = new BC06DataModel(device, listZdataZeroSpeed, stop_engine_minute, stop_air_minute, sensors, locations);
					if (bc6.getValid())
					{
						rs.Add(bc6);
					}
					listZdataZeroSpeed.Clear();
				}
			}
		}
		return rs;
	}

	public static List<BC07DataModel> ProcessBC07(string username, DateTime from, DateTime to, string license_plates, string start_address, string end_address, int min_distance, int max_distance)
	{
		string start_address2 = start_address;
		string end_address2 = end_address;
		List<BC07DataModel> rs = new List<BC07DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 2)
			{
				continue;
			}
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			if (sensors.Count > 0)
			{
				zdatas = FuelUtils.ProcessNullValueFuel(zdatas, sensors[0], from, to);
			}
			List<ZData> currentSegment = new List<ZData>();
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > 0.0)
				{
					currentSegment.Add(zdata);
					continue;
				}
				currentSegment.Add(zdata);
				BC07DataModel bc8 = new BC07DataModel(device, currentSegment, sensors, locations);
				if (bc8.getValid())
				{
					rs.Add(bc8);
				}
				currentSegment.Clear();
			}
			if (currentSegment.Count > 0)
			{
				BC07DataModel bc9 = new BC07DataModel(device, currentSegment, sensors, locations);
				if (bc9.getValid())
				{
					rs.Add(bc9);
				}
			}
		}
		if (start_address2 == null || end_address2 == null)
		{
			return rs.Where((BC07DataModel a) => (start_address2 == null || a.StartLocation.ToLower().Contains(start_address2.ToLower())) && (end_address2 == null || a.EndLocation.ToLower().Contains(end_address2.ToLower())) && a.TotalDistance >= (double)min_distance && a.TotalDistance <= (double)max_distance).ToList();
		}
		List<BC07DataModel> result = new List<BC07DataModel>();
		List<BC07DataModel> temp = new List<BC07DataModel>();
		bool isStart = false;
		foreach (BC07DataModel bc7 in rs)
		{
			if (isStart)
			{
				temp.Add(bc7);
				if (bc7.EndLocation.ToLower().Contains(end_address2.ToLower()) && temp.Count > 0)
				{
					result.Add(new BC07DataModel(temp));
					temp.Clear();
					isStart = false;
				}
			}
			else if (bc7.StartLocation.ToLower().Contains(start_address2.ToLower()))
			{
				temp.Add(bc7);
				isStart = true;
			}
		}
		return result.Where((BC07DataModel a) => a.TotalDistance >= (double)min_distance && a.TotalDistance <= (double)max_distance).ToList();
	}

	public static List<BC08DataModel> ProcessBC08(string username, DateTime from, DateTime to, string license_plates, int min_minute, string engine_status)
	{
		List<BC08DataModel> rs = new List<BC08DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 2)
			{
				continue;
			}
			List<ZData> listZdataEngine = new List<ZData>();
			int compareValue = ((engine_status == "ON") ? 1 : 0);
			for (int i = 0; i < zdatas.Count; i++)
			{
				bool needToPack = false;
				ZData zdata = zdatas[i];
				if (zdata.input10 == compareValue)
				{
					listZdataEngine.Add(zdata);
				}
				else
				{
					listZdataEngine.Add(zdata);
					TimeSpan difTime = listZdataEngine.Last().timestamp - listZdataEngine.First().timestamp;
					if (difTime >= TimeSpan.FromMinutes(min_minute))
					{
						needToPack = true;
					}
					else
					{
						listZdataEngine.Clear();
					}
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					BC08DataModel bc8 = new BC08DataModel(device, listZdataEngine, locations);
					if (bc8.getValid())
					{
						rs.Add(bc8);
					}
					listZdataEngine.Clear();
				}
			}
		}
		return rs;
	}

	public static List<BC09DataModel> ProcessBC09(string username, DateTime from, DateTime to, string? license_plates)
	{
		List<BC09DataModel> rs = new List<BC09DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			DateTime currentFrom = from;
			while (currentFrom <= to)
			{
				DateTime currentTo = currentFrom.Date.AddDays(1.0).AddTicks(-1L);
				if (currentTo > to)
				{
					currentTo = to;
				}
				List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, currentFrom, currentTo);
				List<ZData> lstData = new List<ZData>();
				if (zdatas.Count > 1)
				{
					int status = zdatas[0].input10;
					for (int i = 0; i < zdatas.Count; i++)
					{
						ZData zdata = zdatas[i];
						if (zdata.input10 != status)
						{
							if (lstData.Count >= 2)
							{
								lstData.Add(zdata);
								BC09DataModel bc11 = new BC09DataModel(device, new List<ZData>(lstData), rs.Count + 1);
								if (bc11.getValid())
								{
									rs.Add(bc11);
								}
							}
							lstData.Clear();
							status = zdata.input10;
						}
						lstData.Add(zdata);
						if (i == zdatas.Count - 1 && lstData.Count >= 2)
						{
							BC09DataModel bc10 = new BC09DataModel(device, new List<ZData>(lstData), rs.Count + 1);
							if (bc10.getValid())
							{
								rs.Add(bc10);
							}
						}
					}
				}
				currentFrom = currentFrom.Date.AddDays(1.0);
			}
		}
		return rs;
	}

	public static List<BC10DataModel> ProcessBC10(string username, DateTime from, DateTime to, string? license_plates)
	{
		List<BC10DataModel> rs = new List<BC10DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		bool isNeedToPack = false;
		foreach (DeviceInfo device in devices)
		{
			DateTime currentFrom = from.Date;
			while (currentFrom <= to)
			{
				DateTime currentTo = currentFrom.Date.AddDays(1.0).AddTicks(-1L);
				if (currentTo > to)
				{
					currentTo = to;
				}
				List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, currentFrom, currentTo);
				List<ZData> lstData = new List<ZData>();
				if (zdatas.Count > 1)
				{
					int status = zdatas[0].input;
					for (int i = 0; i < zdatas.Count; i++)
					{
						ZData zdata = zdatas[i];
						if (zdata.input != status)
						{
							if (lstData.Count >= 2)
							{
								lstData.Add(zdata);
								BC10DataModel bc11 = new BC10DataModel(device, new List<ZData>(lstData), rs.Count + 1);
								if (bc11.getValid())
								{
									rs.Add(bc11);
								}
							}
							lstData.Clear();
							status = zdata.input;
						}
						lstData.Add(zdata);
						if (i == zdatas.Count - 1 && lstData.Count >= 2)
						{
							BC10DataModel bc10 = new BC10DataModel(device, new List<ZData>(lstData), rs.Count + 1);
							if (bc10.getValid())
							{
								rs.Add(bc10);
							}
						}
					}
				}
				currentFrom = currentFrom.Date.AddDays(1.0);
			}
		}
		return rs;
	}

	public static List<BC11DataModel> ProcessBC11(string username, DateTime from, DateTime to, string? license_plates)
	{
		List<BC11DataModel> rs = new List<BC11DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 1)
			{
				continue;
			}
			List<ZData> listZdataOpenAir = new List<ZData>();
			bool needToPack = false;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.input11 == 1)
				{
					listZdataOpenAir.Add(zdata);
				}
				else if (listZdataOpenAir.Count > 0)
				{
					listZdataOpenAir.Add(zdata);
					needToPack = true;
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					BC11DataModel bc11 = new BC11DataModel(device, listZdataOpenAir, locations);
					if (bc11.getValid())
					{
						rs.Add(bc11);
					}
					listZdataOpenAir.Clear();
					needToPack = false;
				}
			}
		}
		return rs;
	}

	public static List<BC12DataModel> ProcessBC12(string username, DateTime from, DateTime to, string? license_plates, string? status, string? driver_codes)
	{
		List<BC12DataModel> rs = new List<BC12DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> drivers = (string.IsNullOrEmpty(driver_codes) ? new List<string>() : driver_codes.Split(',').ToList());
		List<string> statusSelected = (string.IsNullOrEmpty(status) ? new List<string> { "0", "1" } : status.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		if (drivers.Count == 0)
		{
			foreach (DeviceInfo device2 in devices)
			{
				List<ZDriver> driverLoginHistorys2 = MongoCommon.GetZDriverFromToByDeviceId(device2.Id, from, to);
				foreach (ZDriver history2 in driverLoginHistorys2)
				{
					if (statusSelected.Contains(history2.action_type.ToString()))
					{
						BC12DataModel bc13 = new BC12DataModel(rs.Count + 1, device2, history2);
						rs.Add(bc13);
					}
				}
			}
		}
		else
		{
			foreach (DeviceInfo device in devices)
			{
				foreach (string driver in drivers)
				{
					List<ZDriver> driverLoginHistorys = MongoCommon.GetZDriverFromToByDeviceIdAndDriver(driver, device.Id, from, to);
					foreach (ZDriver history in driverLoginHistorys)
					{
						if (statusSelected.Contains(history.action_type.ToString()))
						{
							BC12DataModel bc12 = new BC12DataModel(rs.Count + 1, device, history);
							rs.Add(bc12);
						}
					}
				}
			}
		}
		return rs;
	}

	public static List<BC13DataModel> ProcessBC13(string username, DateTime from, DateTime to, string? license_plates, int? status = 0)
	{
		List<BC13DataModel> rs = new List<BC13DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 2)
			{
				continue;
			}
			bool isTurnOn = false;
			bool needToPack = false;
			List<ZData> lstZdataOpenBen = new List<ZData>();
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.input12 == status)
				{
					lstZdataOpenBen.Add(zdata);
				}
				else if (lstZdataOpenBen.Count > 0)
				{
					lstZdataOpenBen.Add(zdata);
					needToPack = true;
				}
				if (!needToPack && i != zdatas.Count - 1)
				{
					continue;
				}
				if (lstZdataOpenBen.Count > 1)
				{
					BC13DataModel bc13 = new BC13DataModel(device, lstZdataOpenBen, locations);
					if (bc13.getValid())
					{
						rs.Add(bc13);
					}
				}
				lstZdataOpenBen.Clear();
				needToPack = false;
			}
		}
		return rs;
	}

	public static List<BC14DataModel> ProcessBC14(string username, DateTime from, DateTime to, string license_plate)
	{
		List<BC14DataModel> rs = new List<BC14DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plate) ? new List<string>() : license_plate.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			foreach (ZData zdata in zdatas)
			{
				zdata.address = AddressLookup.TakeAddress(zdata.latitude, zdata.longitude, locations);
				BC14DataModel bc14 = new BC14DataModel(zdata.timestamp, zdata.latitude, zdata.longitude, zdata.address);
				rs.Add(bc14);
			}
		}
		return rs;
	}

	public static List<BC15DataModel> ProcessBC15(string username, DateTime from, DateTime to, string license_plate)
	{
		List<BC15DataModel> rs = new List<BC15DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plate) ? new List<string>() : license_plate.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZSpeed> zspeeds = MongoCommon.GetZSpeedFromToASC(device.Id, from, to);
			foreach (ZSpeed zspeed in zspeeds)
			{
				zspeed.address = AddressLookup.TakeAddress(zspeed.latitude, zspeed.longitude, locations);
				string parsedHistorySpeed = MF.ParseHistorySpeed(zspeed.history);
				BC15DataModel bc15 = new BC15DataModel(zspeed.timestamp, parsedHistorySpeed, zspeed.address);
				rs.Add(bc15);
			}
		}
		return rs;
	}

	public static List<BC16DataModel> ProcessBC16(string username, DateTime from, DateTime to, string license_plates)
	{
		List<BC16DataModel> rs = new List<BC16DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			Dictionary<DateTime, List<ZData>> overLists = ReportUtils.GetListDataOverSpeed(zdatas, device.TransportType.MaxSpeed);
			foreach (KeyValuePair<DateTime, List<ZData>> item in overLists)
			{
				item.Deconstruct(out var _, out var value);
				List<ZData> listZdataOverSpeed = value;
				BC16DataModel bc16 = new BC16DataModel(device, listZdataOverSpeed, locations);
				if (bc16.getValid())
				{
					rs.Add(bc16);
				}
			}
		}
		return rs;
	}

	public static List<BC17DataModel> ProcessBC17(string username, DateTime from, DateTime to, string license_plates, bool isOver4h)
	{
		List<BC17DataModel> rs = new List<BC17DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			List<ZData> lstZdataSpeedGreaterZero = new List<ZData>();
			List<ZData> listZdataSpeedZero = new List<ZData>();
			bool needToPack = false;
			bool isReset = false;
			if (zdatas.Count <= 1)
			{
				continue;
			}
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					if (lstZdataSpeedGreaterZero.Count != 0 && lstZdataSpeedGreaterZero.First().driver_code != zdata.driver_code)
					{
						needToPack = true;
						isReset = true;
					}
					lstZdataSpeedGreaterZero.Add(zdata);
					if (listZdataSpeedZero.Count != 0)
					{
						if (lstZdataSpeedGreaterZero.Count != 0)
						{
							listZdataSpeedZero.Add(zdata);
							long difTime2 = listZdataSpeedZero.Last().timestamp_utc - listZdataSpeedZero.First().timestamp_utc;
							if (difTime2 > Constants.TIME_CHECK_MOVING)
							{
								lstZdataSpeedGreaterZero.RemoveAt(lstZdataSpeedGreaterZero.Count - 1);
								lstZdataSpeedGreaterZero.Add(listZdataSpeedZero.First());
								needToPack = true;
								isReset = true;
							}
						}
						listZdataSpeedZero.Clear();
					}
				}
				else if (lstZdataSpeedGreaterZero.Count > 0)
				{
					ZData last = lstZdataSpeedGreaterZero.Last();
					double distance = MF.CalcDistance(zdata.latitude, zdata.longitude, last.latitude, last.longitude);
					if (distance > Constants.DISTANCE_FOR_DRIVING && listZdataSpeedZero.Count == 0)
					{
						lstZdataSpeedGreaterZero.Add(zdata);
					}
					else
					{
						listZdataSpeedZero.Add(zdata);
					}
				}
				if (i < zdatas.Count - 1)
				{
					TimeSpan difTime = zdatas[i + 1].timestamp - zdata.timestamp;
					if (difTime > TimeSpan.FromMinutes(15.0))
					{
						needToPack = true;
					}
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					BC17DataModel bc17 = new BC17DataModel(device, lstZdataSpeedGreaterZero, isOver4h, locations);
					if (bc17.getValid())
					{
						rs.Add(bc17);
					}
					lstZdataSpeedGreaterZero.Clear();
					listZdataSpeedZero.Clear();
					if (isReset)
					{
						lstZdataSpeedGreaterZero.Add(zdata);
						isReset = false;
					}
					needToPack = false;
				}
			}
		}
		return rs;
	}

	public static List<BC18DataModel> ProcessBC18(string username, DateTime from, DateTime to, string license_plates)
	{
		List<BC18DataModel> rs = new List<BC18DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 2)
			{
				continue;
			}
			List<ZData> lstZdataStop = new List<ZData>();
			List<ZData> lstZdataMoving = new List<ZData>();
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					lstZdataMoving.Add(zdata);
					if (lstZdataStop.Count > 0)
					{
						lstZdataStop.Add(zdata);
						BC18DataModel bc18 = new BC18DataModel(device, lstZdataStop, locations);
						if (bc18.getValid())
						{
							rs.Add(bc18);
						}
						lstZdataStop.Clear();
					}
				}
				else if (lstZdataMoving.Count > 0)
				{
					ZData last = lstZdataMoving.Last();
					double distance = MF.CalcDistance(last.latitude, last.longitude, zdata.latitude, zdata.longitude);
					if (distance > Constants.DISTANCE_FOR_DRIVING && lstZdataStop.Count == 0)
					{
						lstZdataMoving.Add(zdata);
						continue;
					}
					lstZdataStop.Add(zdata);
					lstZdataMoving.Clear();
				}
				else
				{
					lstZdataStop.Add(zdata);
				}
			}
		}
		return rs;
	}

	public static List<BC19DataModel> ProcessBC19(string username, DateTime from, DateTime to, string license_plates)
	{
		List<BC19DataModel> rs = new List<BC19DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			Dictionary<DateTime, List<ZData>> overLists = ReportUtils.GetListDataOverSpeed(zdatas, device.TransportType.MaxSpeed);
			BC19DataModel bc19 = new BC19DataModel(zdatas, device, overLists);
			if (bc19.getValid())
			{
				rs.Add(bc19);
			}
		}
		return rs;
	}

	public static List<BC20DataModel> ProcessBC20(string username, DateTime from, DateTime to, string driver_code)
	{
		List<BC20DataModel> rs = new List<BC20DataModel>();
		Dictionary<string, BC20DataModel> driverCodeData = new Dictionary<string, BC20DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> drivers = (string.IsNullOrEmpty(driver_code) ? new List<string>() : driver_code.Split(',').ToList());
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = new List<ZData>();
			zdatas = ((drivers.Count <= 0) ? MongoCommon.GetZDataFromToASC(device.Id, from, to) : MongoCommon.GetZDataFromToAndDrivers(device.Id, from, to, drivers));
			List<ZData> listZdataSpeedGreaterZero = new List<ZData>();
			List<ZData> listZdataSpeedZero = new List<ZData>();
			bool isChangeDriver = false;
			bool needToPack = false;
			List<ZData> listZdataOverSpeed = new List<ZData>();
			bool needToPackOverSpeed = false;
			if (zdatas.Count <= 1)
			{
				continue;
			}
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				ZData zdata = zdatas[i];
				double distance_coefficient = ((zdata.param_distance == 0.0) ? device.ParamDistance : zdata.param_distance);
				if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					if (drivers.Count > 0 && !string.IsNullOrEmpty(zdata.driver_code) && !drivers.Contains(zdata.driver_code))
					{
						continue;
					}
					if (string.IsNullOrEmpty(zdata.driver_code))
					{
						zdata.driver_code = Constants.UNKNOWN;
					}
					listZdataSpeedGreaterZero.Add(zdata);
					if (!driverCodeData.ContainsKey(zdata.driver_code))
					{
						driverCodeData[zdata.driver_code] = new BC20DataModel();
						dynamic obj = ((zdata.driver_info == null) ? null : JsonConvert.DeserializeObject<object>(zdata.driver_info));
						if (obj != null && obj.Name != null)
						{
							driverCodeData[zdata.driver_code].DriverName = (string)obj.Name;
						}
						if (obj != null && obj.License != null)
						{
							driverCodeData[zdata.driver_code].DriverLicenseNumber = (string)obj.License;
						}
					}
					if (zdata.speed > (double)device.TransportType.MaxSpeed)
					{
						listZdataOverSpeed.Add(zdata);
					}
					else if (listZdataOverSpeed.Count > 0)
					{
						needToPackOverSpeed = true;
					}
					if (listZdataSpeedGreaterZero.Count > 1)
					{
						if (listZdataSpeedGreaterZero.First().driver_code != zdata.driver_code)
						{
							needToPack = true;
							isChangeDriver = true;
						}
						ZData last2 = listZdataSpeedGreaterZero.Last();
						ZData beforeLast = listZdataSpeedGreaterZero[listZdataSpeedGreaterZero.Count - 2];
						double distance2 = MF.CalcDistance(last2.latitude, last2.longitude, beforeLast.latitude, beforeLast.longitude);
						TimeSpan difTime4 = last2.timestamp - beforeLast.timestamp;
						double speed2 = distance2 / (difTime4.TotalSeconds / 3600.0);
						if (speed2 < Constants.MAX_ACTUAL_SPEED && difTime4 <= TimeSpan.FromMinutes(15.0))
						{
							driverCodeData[listZdataSpeedGreaterZero.First().driver_code].TotalDistance += distance2 * distance_coefficient;
						}
					}
				}
				else if (listZdataSpeedGreaterZero.Count > 0)
				{
					ZData last = listZdataSpeedGreaterZero.Last();
					double distance = MF.CalcDistance(zdata.latitude, zdata.longitude, last.latitude, last.longitude);
					if (distance > Constants.DISTANCE_FOR_DRIVING)
					{
						listZdataSpeedGreaterZero.Add(zdata);
						TimeSpan difTime3 = last.timestamp - zdata.timestamp;
						double speed = distance / (difTime3.TotalSeconds / 3600.0);
						if (speed < Constants.MAX_ACTUAL_SPEED && difTime3 <= TimeSpan.FromMinutes(15.0))
						{
							driverCodeData[listZdataSpeedGreaterZero.First().driver_code].TotalDistance += distance * distance_coefficient;
						}
					}
					else
					{
						listZdataSpeedZero.Add(zdata);
						if (listZdataSpeedGreaterZero.Count != 0)
						{
							long difTime2 = listZdataSpeedZero.Last().timestamp_utc - listZdataSpeedZero.First().timestamp_utc;
							if (difTime2 > Constants.TIME_CHECK_MOVING)
							{
								listZdataSpeedGreaterZero.Add(listZdataSpeedZero.First());
								needToPack = true;
							}
						}
					}
				}
				if (needToPackOverSpeed || i == zdatas.Count - 1)
				{
					if (listZdataOverSpeed.Count > 0)
					{
						TimeSpan difTime = listZdataOverSpeed.Last().timestamp - listZdataOverSpeed.First().timestamp;
						if (difTime > TimeSpan.FromSeconds(Constants.TIME_CHECK_OVER_SPEED))
						{
							ZData first = listZdataOverSpeed.First();
							double avgSpeed = listZdataOverSpeed.Average((ZData zspeed) => zspeed.speed);
							double num = avgSpeed - (double)device.TransportType.MaxSpeed;
							if (num >= 5.0)
							{
								if (!(num < 10.0))
								{
									if (!(num < 20.0))
									{
										if (num < 35.0)
										{
											driverCodeData[first.driver_code].TotalOverSpeed20To35++;
										}
										else
										{
											driverCodeData[first.driver_code].TotalOverSpeedAbove35++;
										}
									}
									else
									{
										driverCodeData[first.driver_code].TotalOverSpeed10To20++;
									}
								}
								else
								{
									driverCodeData[first.driver_code].TotalOverSpeed5To10++;
								}
							}
						}
						listZdataOverSpeed.Clear();
					}
					needToPackOverSpeed = false;
				}
				if (!needToPack && i != zdatas.Count - 1)
				{
					continue;
				}
				if (listZdataSpeedGreaterZero.Count > 0)
				{
					long totalTime = listZdataSpeedGreaterZero.Last().timestamp_utc - listZdataSpeedGreaterZero.First().timestamp_utc;
					if (totalTime > Constants.TIME_DRIVING_CONTINUE_4H)
					{
						driverCodeData[listZdataSpeedGreaterZero.First().driver_code].TotalDrivingOver4h++;
					}
				}
				listZdataSpeedZero.Clear();
				listZdataSpeedGreaterZero.Clear();
				if (isChangeDriver)
				{
					listZdataSpeedGreaterZero.Add(zdata);
					isChangeDriver = false;
				}
				needToPack = false;
			}
		}
		foreach (KeyValuePair<string, BC20DataModel> data in driverCodeData)
		{
			data.Value.ProcessPercentageOverSpeed();
			rs.Add(data.Value);
		}
		return rs;
	}

	public static List<BC21DataModel> ProcessBC21(string username, DateTime from, DateTime to, bool isOver10h, string driver_codes, string license_plates)
	{
		List<BC21DataModel> rs = new List<BC21DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> drivers = (string.IsNullOrEmpty(driver_codes) ? new List<string>() : driver_codes.Split(',').ToList());
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		Dictionary<string, List<List<ZData>>> driverCodeData = new Dictionary<string, List<List<ZData>>>();
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = new List<ZData>();
			zdatas = ((drivers.Count <= 0) ? MongoCommon.GetZDataFromToASC(device.Id, from, to) : MongoCommon.GetZDataFromToAndDrivers(device.Id, from, to, drivers));
			List<ZData> listZdataSpeedGreaterZero = new List<ZData>();
			bool isChangeDriver = false;
			bool needToPack = false;
			if (zdatas.Count > 1)
			{
				for (int i = 0; i < zdatas.Count; i++)
				{
					ZData zdata = zdatas[i];
					if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
					{
						if (string.IsNullOrEmpty(zdata.driver_code))
						{
							zdata.driver_code = Constants.UNKNOWN;
						}
						listZdataSpeedGreaterZero.Add(zdata);
						if (!driverCodeData.ContainsKey(zdata.driver_code))
						{
							driverCodeData[zdata.driver_code] = new List<List<ZData>>();
						}
						if (listZdataSpeedGreaterZero.Count > 1 && listZdataSpeedGreaterZero.First().driver_code != zdata.driver_code)
						{
							needToPack = true;
							isChangeDriver = true;
						}
					}
					else if (zdata.speed == 0.0 && listZdataSpeedGreaterZero.Count > 0)
					{
						listZdataSpeedGreaterZero.Add(zdata);
						needToPack = true;
					}
					if (needToPack || i == zdatas.Count - 1)
					{
						if (listZdataSpeedGreaterZero.Count > 1)
						{
							driverCodeData[listZdataSpeedGreaterZero.First().driver_code].Add(new List<ZData>(listZdataSpeedGreaterZero));
						}
						listZdataSpeedGreaterZero.Clear();
						if (isChangeDriver)
						{
							listZdataSpeedGreaterZero.Add(zdata);
							isChangeDriver = false;
						}
						needToPack = false;
					}
				}
			}
			foreach (KeyValuePair<string, List<List<ZData>>> item in driverCodeData)
			{
				item.Deconstruct(out var _, out var value);
				List<List<ZData>> driverData = value;
				BC21DataModel bc21 = new BC21DataModel(device, driverData, rs.Count + 1, isOver10h, locations);
				if (bc21.getValid())
				{
					rs.Add(bc21);
				}
			}
			driverCodeData.Clear();
		}
		return rs;
	}

	public static List<BC22DataModel> ProcessBC22(string username, DateTime from, DateTime to, string license_plates, string driver_codes, bool isOver48h)
	{
		List<BC22DataModel> rs = new List<BC22DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> drivers = (string.IsNullOrEmpty(driver_codes) ? new List<string>() : driver_codes.Split(',').ToList());
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			Dictionary<string, List<List<ZData>>> driverCodeData = new Dictionary<string, List<List<ZData>>>();
			List<ZData> zdatas = new List<ZData>();
			zdatas = ((drivers.Count <= 0) ? MongoCommon.GetZDataFromToASC(device.Id, from, to) : MongoCommon.GetZDataFromToAndDrivers(device.Id, from, to, drivers));
			List<ZData> listZdataSpeedGreaterZero = new List<ZData>();
			bool isChangeDriver = false;
			bool needToPack = false;
			if (zdatas.Count <= 1)
			{
				continue;
			}
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					if (string.IsNullOrEmpty(zdata.driver_code))
					{
						zdata.driver_code = Constants.UNKNOWN;
					}
					listZdataSpeedGreaterZero.Add(zdata);
					if (!driverCodeData.ContainsKey(zdata.driver_code))
					{
						driverCodeData[zdata.driver_code] = new List<List<ZData>>();
					}
					if (listZdataSpeedGreaterZero.Count > 0 && listZdataSpeedGreaterZero.First().driver_code != zdata.driver_code)
					{
						needToPack = true;
						isChangeDriver = true;
					}
				}
				else if (zdata.speed == 0.0 && listZdataSpeedGreaterZero.Count > 0)
				{
					listZdataSpeedGreaterZero.Add(zdata);
					needToPack = true;
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					if (listZdataSpeedGreaterZero.Count > 1)
					{
						driverCodeData[listZdataSpeedGreaterZero.First().driver_code].Add(new List<ZData>(listZdataSpeedGreaterZero));
					}
					listZdataSpeedGreaterZero.Clear();
					if (isChangeDriver)
					{
						listZdataSpeedGreaterZero.Add(zdata);
						isChangeDriver = false;
					}
					needToPack = false;
				}
			}
			foreach (KeyValuePair<string, List<List<ZData>>> item in driverCodeData)
			{
				item.Deconstruct(out var _, out var value);
				List<List<ZData>> driverData = value;
				BC22DataModel bc22 = new BC22DataModel(device, driverData, rs.Count + 1, isOver48h, locations);
				if (bc22.getValid())
				{
					rs.Add(bc22);
				}
			}
		}
		return rs;
	}

	public static List<BC24Device> ProcessBC24Devices(string username, string license_plate)
	{
		List<BC24Device> rs = new List<BC24Device>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plate) ? new List<string>() : license_plate.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			if (sensors.Count != 0)
			{
				BC24Device bc24 = new BC24Device(device);
				rs.Add(bc24);
			}
		}
		return rs;
	}

	public static List<BC24DataChartModel> ProcessBC24DataChart(string username, DateTime from, DateTime to, string license_plate)
	{
		List<BC24DataChartModel> rs = new List<BC24DataChartModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plate) ? new List<string>() : license_plate.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			if (sensors.Count == 0)
			{
				continue;
			}
			foreach (Sensor sensor in sensors)
			{
				List<ZData> zdatas = new List<ZData>();
				DateTime date = from.Date;
				while (date <= to.AddSeconds(-1.0).Date)
				{
					List<ZData> zdataByDate = MongoCommon.GetZDataFromToASC(device.Id, date, date.AddDays(1.0));
					zdatas.AddRange(FuelUtils.ProcessNullValueFuel(zdataByDate, sensor, date, date.AddDays(1.0)));
					date = date.AddDays(1.0);
				}
				BC24DataChartModel bc24 = new BC24DataChartModel(device, sensor, zdatas);
				rs.Add(bc24);
			}
			break;
		}
		return rs;
	}

	public static BC24FuelHistoryModel ProcessBC24FuelHistory(string username, DateTime from, DateTime to, string license_plate, int pageIndex, int pageSize, long sensorId)
	{
		string license_plate2 = license_plate;
		BC24FuelHistoryModel rs = new BC24FuelHistoryModel();
		List<UpdateFuelHistory> lstFuelHistory = new List<UpdateFuelHistory>();
		SummaryFuel summary = new SummaryFuel();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		if (!string.IsNullOrEmpty(license_plate2))
		{
			devices = devices.Where((DeviceInfo a) => license_plate2 == a.Id.ToString()).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			if (sensors.Count > 0)
			{
				sensors = sensors.Where((Sensor a) => a.Id == sensorId).ToList();
			}
			if (sensors == null || sensors.Count == 0)
			{
				continue;
			}
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 0)
			{
				continue;
			}
			foreach (Sensor sensor in sensors)
			{
				zdatas = FuelUtils.ProcessNullValueFuel(zdatas, sensor, from, to);
				List<FuelChangeData> fuelChangeDatas = FuelUtils.ProcessFuelChangeData(zdatas, sensor, locations);
				for (int i = 0; i < fuelChangeDatas.Count; i++)
				{
					UpdateFuelHistory fuelHistory = new UpdateFuelHistory(fuelChangeDatas[i], i + 1);
					lstFuelHistory.Add(fuelHistory);
				}
				summary.FirstRemainingFuel = MF.GetFuelByLinearInterpolation(zdatas.First(), sensor);
				summary.FinalRemainingFuel = MF.GetFuelByLinearInterpolation(zdatas.Last(), sensor);
				summary.FillFuel = fuelChangeDatas.Where((FuelChangeData data) => data.ChangeFuelNumber > 0.0).Sum((FuelChangeData data) => data.ChangeFuelNumber);
				summary.DischargeFuel = fuelChangeDatas.Where((FuelChangeData data) => data.ChangeFuelNumber < 0.0).Sum((FuelChangeData data) => data.ChangeFuelNumber);
				summary.ConsumptionFuel = summary.FirstRemainingFuel + summary.FillFuel - (summary.FinalRemainingFuel + Math.Abs(summary.DischargeFuel));
				summary.ConsumptionFuel = ((summary.ConsumptionFuel < 0.0) ? 0.0 : summary.ConsumptionFuel);
				rs.Summary = new ReportTemplate(summary);
				rs.FuelChange = new ReportTemplate(PageUtils<UpdateFuelHistory>.ToPageList(lstFuelHistory.AsQueryable(), pageIndex, pageSize));
			}
		}
		return rs;
	}

	public static Dictionary<string, List<BC25DataModel>> ProcessBC25(string username, DateTime from, DateTime to, string license_plates, bool isDelete = false)
	{
		DateTime nowDate = DateTime.UtcNow.AddHours(7.0).Date;
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return new Dictionary<string, List<BC25DataModel>>();
		}
		if (isDelete)
		{
			BC25DataModel.DeleteFromToForDevices(devices.Select((DeviceInfo d) => d.Id), from, to);
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		IMongoCollection<BC25DataModel> bc25_collection = Program.mongoDb.GetCollection<BC25DataModel>("tbl_bc25_date_reports", (MongoCollectionSettings)null);
		Dictionary<string, List<BC25DataModel>> rs = new Dictionary<string, List<BC25DataModel>>();
		foreach (DeviceInfo device in devices)
		{
			string key = (string.IsNullOrEmpty(device.NumberPlate) ? device.Name : device.NumberPlate);
			rs[key] = new List<BC25DataModel>();
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			Dictionary<string, List<BC25DataModel>> avaiable_reports = BC25DataModel.GetFromToByDeviceAsDateDict(device, from, to);
			if (sensors.Count <= 0)
			{
				continue;
			}
			DateTime date = from.Date;
			while (date <= to.Date)
			{
				string datestr = date.ToString("yyyy-MM-dd");
				if (!avaiable_reports.ContainsKey(datestr))
				{
					avaiable_reports[datestr] = new List<BC25DataModel>();
					List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, date, date.AddDays(1.0).AddHours(2.0));
					foreach (Sensor sensor in sensors)
					{
						List<ZData> listZdata = FuelUtils.ProcessNullValueFuel(zdatas, sensor, from, to);
						List<FuelChangeData> fuelChangeDatas = FuelUtils.ProcessFuelChangeData(listZdata, sensor, locations);
						foreach (FuelChangeData fuelChangeData in fuelChangeDatas)
						{
							BC25DataModel report2 = new BC25DataModel(fuelChangeData, sensor, avaiable_reports[datestr].Count + 1, device);
							if (!report2.getValid())
							{
								continue;
							}
							avaiable_reports[datestr].Add(report2);
							if (date < nowDate)
							{
								try
								{
									bc25_collection.InsertOne(report2, (InsertOneOptions)null, default(CancellationToken));
								}
								catch (Exception ex2)
								{
									Program.WriteError("Insert BC25 report to MongoDB error: " + ex2.Message);
								}
							}
						}
					}
				}
				if (avaiable_reports[datestr].Count > 0)
				{
					if (avaiable_reports[datestr].First().sensor_id != 0L)
					{
						rs[key].AddRange(avaiable_reports[datestr]);
					}
				}
				else
				{
					BC25DataModel report = new BC25DataModel(device.Id, date.AddHours(12.0));
					try
					{
						bc25_collection.InsertOne(report, (InsertOneOptions)null, default(CancellationToken));
					}
					catch (Exception ex)
					{
						Program.WriteError("Insert default BC25 report to MongoDB error: " + ex.Message);
					}
				}
				date = date.AddDays(1.0);
			}
			for (int i = 0; i < rs[key].Count; i++)
			{
				rs[key][i].No = i + 1;
			}
		}
		return rs;
	}

	public static Dictionary<string, List<BC26DataModel>> ProcessBC26(string username, DateTime from, DateTime to, string device_ids, bool isDelete = false)
	{
		DateTime nowDate = DateTime.UtcNow.AddHours(7.0).Date;
		IMongoCollection<BC26DataModel> bc26_collection = Program.mongoDb.GetCollection<BC26DataModel>("tbl_bc26_date_reports", (MongoCollectionSettings)null);
		Dictionary<string, List<BC26DataModel>> rs = new Dictionary<string, List<BC26DataModel>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> ids = (string.IsNullOrEmpty(device_ids) ? new List<string>() : device_ids.Split(',').ToList());
		if (ids.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => ids.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		if (isDelete)
		{
			BC26DataModel.DeleteFromToForDevices(devices.Select((DeviceInfo d) => d.Id), from, to);
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "fuel");
			Dictionary<string, BC26DataModel> reports = BC26DataModel.GetFromToByDevice(device, from, to);
			string key = (string.IsNullOrEmpty(device.NumberPlate) ? device.Name : device.NumberPlate);
			if (!rs.ContainsKey(key))
			{
				rs[key] = new List<BC26DataModel>();
			}
			DateTime date = from.Date;
			while (date <= to.AddSeconds(-1.0).Date)
			{
				string datestr = date.ToString("dd-MM-yyyy");
				if (!reports.ContainsKey(datestr))
				{
					List<ZData> zdatas = MongoCommon.GetZDataByDate(device.Id, date);
					BC26DataModel report = new BC26DataModel(datestr, zdatas, sensors, rs[key].Count + 1, device, date, date.AddDays(1.0), locations, isDelete);
					if (report.getValid())
					{
						rs[key].Add(report);
						if (date < nowDate)
						{
							try
							{
								bc26_collection.InsertOne(report, (InsertOneOptions)null, default(CancellationToken));
							}
							catch (Exception ex)
							{
								Program.WriteError("Insert BC26 report to MongoDB error: " + ex.Message);
							}
						}
					}
				}
				else
				{
					rs[key].Add(reports[datestr]);
				}
				date = date.AddDays(1.0);
			}
		}
		return rs;
	}

	public static List<BC24Device> ProcessBC27Devices(string username, string license_plate)
	{
		List<BC24Device> rs = new List<BC24Device>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plate) ? new List<string>() : license_plate.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "temperature");
			if (sensors.Count != 0)
			{
				BC24Device bc24 = new BC24Device(device);
				rs.Add(bc24);
			}
		}
		return rs;
	}

	public static Dictionary<string, List<BC27DataModel>> ProcessBC27(string username, DateTime from, DateTime to, string license_plates)
	{
		Dictionary<string, List<BC27DataModel>> rs = new Dictionary<string, List<BC27DataModel>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "temperature");
			string key = (string.IsNullOrEmpty(device.NumberPlate) ? device.Name : device.NumberPlate);
			if (sensors.Count > 0)
			{
				rs.Add(key, new List<BC27DataModel>());
			}
			foreach (Sensor sensor in sensors)
			{
				List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
				BC27DataModel bc27 = new BC27DataModel(zdatas, sensor);
				rs[key].Add(bc27);
			}
		}
		return rs;
	}

	public static Dictionary<string, List<BC28DataModel>> ProcessBC28(string username, DateTime from, DateTime to, string license_plates)
	{
		Dictionary<string, List<BC28DataModel>> rs = new Dictionary<string, List<BC28DataModel>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByDeviceId(device.Id, "temperature");
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 0)
			{
				continue;
			}
			string key = (string.IsNullOrEmpty(device.NumberPlate) ? device.Name : device.NumberPlate);
			if (!rs.ContainsKey(key))
			{
				rs.Add(key, new List<BC28DataModel>());
			}
			foreach (ZData zdata in zdatas)
			{
				BC28DataModel bc28 = new BC28DataModel(device, zdata, rs[key].Count + 1, sensors, locations);
				rs[key].Add(bc28);
			}
		}
		return rs;
	}

	public static Dictionary<string, List<BC29DataModel>> ProcessBC29(string username, DateTime from, DateTime to, string license_plates, long time_stop)
	{
		Dictionary<string, List<BC29DataModel>> rs = new Dictionary<string, List<BC29DataModel>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			Dictionary<string, List<ZData>> zdataDates = MongoCommon.GetZDataFromToASCAsDateDict(device.Id, from, to);
			foreach (KeyValuePair<string, List<ZData>> item in zdataDates)
			{
				item.Deconstruct(out var key, out var value);
				string date = key;
				List<ZData> zdatas = value;
				List<ZData> lstZdataSpeedGreaterZero = new List<ZData>();
				List<ZData> listZdataSpeedZero = new List<ZData>();
				bool needToPack = false;
				for (int i = 0; i < zdatas.Count; i++)
				{
					ZData zdata = zdatas[i];
					if (zdata.speed > 0.0)
					{
						if (listZdataSpeedZero.Count > 0)
						{
							needToPack = true;
						}
						else
						{
							lstZdataSpeedGreaterZero.Add(zdata);
						}
					}
					else
					{
						listZdataSpeedZero.Add(zdata);
					}
					if (needToPack || i == zdatas.Count - 1)
					{
						if (listZdataSpeedZero.Count > 0)
						{
							lstZdataSpeedGreaterZero.Add(listZdataSpeedZero.First());
						}
						if (!rs.ContainsKey(date))
						{
							rs[date] = new List<BC29DataModel>();
						}
						BC29DataModel bc29 = new BC29DataModel(lstZdataSpeedGreaterZero, listZdataSpeedZero, rs[date].Count + 1, time_stop, locations);
						if (bc29.getValid())
						{
							rs[date].Add(bc29);
						}
						lstZdataSpeedGreaterZero.Clear();
						listZdataSpeedZero.Clear();
						lstZdataSpeedGreaterZero.Add(zdata);
						needToPack = false;
					}
				}
			}
		}
		return rs;
	}

	public static List<BC34DataModel> ProcessBC34(string username)
	{
		List<BC34DataModel> rs = new List<BC34DataModel>();
		List<Sensor> sensors = MysqlCommon.GetSensorByUsername(username, null);
		for (int i = 0; i < sensors.Count; i++)
		{
			Sensor sensor = sensors[i];
			BC34DataModel bc34 = new BC34DataModel(sensor, i + 1);
			if (bc34.getValid())
			{
				rs.Add(bc34);
			}
		}
		return rs;
	}

	public static List<BC36DataModel> ProcessBC36(string username, DateTime from, DateTime to, string license_plates, string business_units, string manage_departments)
	{
		List<BC36DataModel> rs = new List<BC36DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> bsUnits = (string.IsNullOrEmpty(business_units) ? new List<string>() : business_units.Split(',').ToList());
		List<string> mgnDepartment = (string.IsNullOrEmpty(manage_departments) ? new List<string>() : manage_departments.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (bsUnits.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => bsUnits.Contains(a.User.BusinessUnit)).ToList();
		}
		if (mgnDepartment.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => mgnDepartment.Contains(a.ManageDepartment)).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 1)
			{
				continue;
			}
			List<ZData> listZdataOverSpeed = new List<ZData>();
			bool needToPack = false;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > (double)device.TransportType.MaxSpeed)
				{
					listZdataOverSpeed.Add(zdata);
				}
				else if (listZdataOverSpeed.Count > 0)
				{
					TimeSpan difTime = listZdataOverSpeed.Last().timestamp - listZdataOverSpeed.First().timestamp;
					if (difTime > TimeSpan.FromSeconds(Constants.TIME_CHECK_OVER_SPEED))
					{
						needToPack = true;
					}
					else
					{
						listZdataOverSpeed.Clear();
					}
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					BC36DataModel bc36 = new BC36DataModel(listZdataOverSpeed, device, rs.Count + 1, locations);
					if (bc36.getValid())
					{
						rs.Add(bc36);
					}
					listZdataOverSpeed.Clear();
					needToPack = false;
				}
			}
		}
		return rs;
	}

	public static List<BC37DataModel> ProcessBC37(string username, DateTime from, DateTime to, string license_plates, string business_units, string manage_departments)
	{
		List<BC37DataModel> rs = new List<BC37DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> bsUnits = (string.IsNullOrEmpty(business_units) ? new List<string>() : business_units.Split(',').ToList());
		List<string> mgnDepartment = (string.IsNullOrEmpty(manage_departments) ? new List<string>() : manage_departments.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (bsUnits.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => bsUnits.Contains(a.User.BusinessUnit)).ToList();
		}
		if (mgnDepartment.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => mgnDepartment.Contains(a.ManageDepartment)).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 1)
			{
				continue;
			}
			List<ZData> listZdataOverSpeed = new List<ZData>();
			List<List<ZData>> dataOverSpeeds = new List<List<ZData>>();
			List<ZData> lstZdataRun = new List<ZData>();
			double totalDistance = 0.0;
			bool needToPack = false;
			TimeSpan totalDriving = TimeSpan.Zero;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > (double)device.TransportType.MaxSpeed)
				{
					listZdataOverSpeed.Add(zdata);
					lstZdataRun.Add(zdata);
				}
				else
				{
					if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
					{
						lstZdataRun.Add(zdata);
					}
					else
					{
						if (lstZdataRun.Count > 0)
						{
							totalDriving += zdata.timestamp - lstZdataRun.First().timestamp;
						}
						lstZdataRun.Clear();
					}
					if (listZdataOverSpeed.Count > 0)
					{
						TimeSpan difTime2 = listZdataOverSpeed.Last().timestamp - listZdataOverSpeed.First().timestamp;
						if (difTime2 > TimeSpan.FromSeconds(Constants.TIME_CHECK_OVER_SPEED))
						{
							needToPack = true;
						}
						else
						{
							listZdataOverSpeed.Clear();
						}
					}
				}
				if ((needToPack || i == zdatas.Count - 1) && listZdataOverSpeed.Count > 1)
				{
					dataOverSpeeds.Add(new List<ZData>(listZdataOverSpeed));
					listZdataOverSpeed.Clear();
					needToPack = false;
				}
				if (i < zdatas.Count - 1)
				{
					double distance_coefficient = ((zdatas[i].param_distance == 0.0) ? device.ParamDistance : zdatas[i].param_distance);
					double distance = MF.CalcDistance(zdatas[i + 1].latitude, zdatas[i + 1].longitude, zdata.latitude, zdata.longitude);
					TimeSpan difTime = zdatas[i + 1].timestamp - zdata.timestamp;
					double speed = distance / (difTime.TotalSeconds / 3600.0);
					if (speed < Constants.MAX_ACTUAL_SPEED && difTime <= TimeSpan.FromMinutes(15.0))
					{
						totalDistance += distance * distance_coefficient;
					}
				}
			}
			BC37DataModel bc37 = new BC37DataModel(dataOverSpeeds, device, rs.Count + 1, totalDistance, totalDriving);
			if (bc37.getValid())
			{
				rs.Add(bc37);
			}
			dataOverSpeeds.Clear();
		}
		return rs;
	}

	public static List<BC38DataModel> ProcessBC38(string username, DateTime from, DateTime to, string license_plates, string business_units, string manage_departments)
	{
		List<BC38DataModel> rs = new List<BC38DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> bsUnits = (string.IsNullOrEmpty(business_units) ? new List<string>() : business_units.Split(',').ToList());
		List<string> mgnDepartment = (string.IsNullOrEmpty(manage_departments) ? new List<string>() : manage_departments.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (bsUnits.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => bsUnits.Contains(a.User.BusinessUnit)).ToList();
		}
		if (mgnDepartment.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => mgnDepartment.Contains(a.ManageDepartment)).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count <= 1)
			{
				continue;
			}
			List<ZData> lstZdataSpeedGreaterZero = new List<ZData>();
			List<ZData> listZdataSpeedZero = new List<ZData>();
			bool needToPack = false;
			bool isReset = false;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					if (lstZdataSpeedGreaterZero.Count != 0 && lstZdataSpeedGreaterZero.First().driver_code != zdata.driver_code)
					{
						needToPack = true;
						isReset = true;
					}
					lstZdataSpeedGreaterZero.Add(zdata);
					if (listZdataSpeedZero.Count != 0)
					{
						if (lstZdataSpeedGreaterZero.Count != 0)
						{
							listZdataSpeedZero.Add(zdata);
							long difTime2 = listZdataSpeedZero.Last().timestamp_utc - listZdataSpeedZero.First().timestamp_utc;
							if (difTime2 > Constants.TIME_CHECK_MOVING)
							{
								lstZdataSpeedGreaterZero.RemoveAt(lstZdataSpeedGreaterZero.Count - 1);
								lstZdataSpeedGreaterZero.Add(listZdataSpeedZero.First());
								needToPack = true;
								isReset = true;
							}
						}
						listZdataSpeedZero.Clear();
					}
				}
				else if (lstZdataSpeedGreaterZero.Count > 0)
				{
					ZData last = lstZdataSpeedGreaterZero.Last();
					double distance = MF.CalcDistance(zdata.latitude, zdata.longitude, last.latitude, last.longitude);
					if (distance > Constants.DISTANCE_FOR_DRIVING)
					{
						lstZdataSpeedGreaterZero.Add(zdata);
					}
					else
					{
						listZdataSpeedZero.Add(zdata);
					}
				}
				if (i < zdatas.Count - 1)
				{
					TimeSpan difTime = zdatas[i + 1].timestamp - zdata.timestamp;
					if (difTime > TimeSpan.FromMinutes(15.0))
					{
						needToPack = true;
					}
				}
				if (!needToPack && i != zdatas.Count - 1)
				{
					continue;
				}
				if (lstZdataSpeedGreaterZero.Count > 0)
				{
					long totalTime = lstZdataSpeedGreaterZero.Last().timestamp_utc - lstZdataSpeedGreaterZero.First().timestamp_utc;
					if (totalTime > Constants.TIME_DRIVING_CONTINUE_4H)
					{
						BC38DataModel bc38 = new BC38DataModel(device, lstZdataSpeedGreaterZero, rs.Count + 1, locations);
						if (bc38.getValid())
						{
							rs.Add(bc38);
						}
					}
				}
				lstZdataSpeedGreaterZero.Clear();
				listZdataSpeedZero.Clear();
				if (isReset)
				{
					lstZdataSpeedGreaterZero.Add(zdata);
					isReset = false;
				}
				needToPack = false;
			}
		}
		return rs;
	}

	public static Dictionary<string, List<BC39DataModel>> ProcessBC39(string username, DateTime from, DateTime to, string license_plates)
	{
		Dictionary<string, List<BC39DataModel>> rs = new Dictionary<string, List<BC39DataModel>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			bool needToPack = false;
			if (zdatas.Count <= 1)
			{
				continue;
			}
			ZData first = zdatas.First();
			ZData last = zdatas.Last();
			List<ZData> lstLost = new List<ZData>();
			TimeSpan firstLossTime = first.timestamp - first.timestamp.Date;
			if (firstLossTime > TimeSpan.FromMinutes(15.0))
			{
				rs.Add(device.NumberPlate, new List<BC39DataModel>());
				lstLost.Add(new ZData(first.timestamp.Date));
				lstLost.Add(first);
				BC39DataModel bc41 = new BC39DataModel(lstLost, rs[device.NumberPlate].Count + 1, locations);
				if (bc41.getValid())
				{
					rs[device.NumberPlate].Add(bc41);
				}
				lstLost.Clear();
			}
			TimeSpan lastLossTime = last.timestamp.Date.AddDays(1.0) - last.timestamp;
			DateTime gmt7Now = DateTime.UtcNow.AddMinutes(420.0);
			if (gmt7Now.Date == last.timestamp.Date)
			{
				lastLossTime = gmt7Now - last.timestamp;
			}
			if (lastLossTime > TimeSpan.FromMinutes(15.0))
			{
				rs.Add(device.NumberPlate, new List<BC39DataModel>());
				lstLost.Add(last);
				lstLost.Add(new ZData((gmt7Now.Date == last.timestamp.Date) ? gmt7Now : last.timestamp.Date.AddDays(1.0)));
				BC39DataModel bc40 = new BC39DataModel(lstLost, rs[device.NumberPlate].Count + 1, locations);
				if (bc40.getValid())
				{
					rs[device.NumberPlate].Add(bc40);
				}
				lstLost.Clear();
			}
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (zdata.satellites == 0 || zdata.satellites == 255 || zdata.gsm_signal == 0)
				{
					lstLost.Add(zdata);
				}
				else if (lstLost.Count > 0)
				{
					lstLost.Add(zdata);
					needToPack = true;
				}
				if (i < zdatas.Count - 1)
				{
					TimeSpan difTime = zdatas[i + 1].timestamp - zdata.timestamp;
					if (difTime > TimeSpan.FromMinutes(15.0))
					{
						lstLost.Add(zdata);
						lstLost.Add(zdatas[i + 1]);
						needToPack = true;
					}
				}
				if (!needToPack && i != zdatas.Count - 1)
				{
					continue;
				}
				if (lstLost.Count > 0)
				{
					if (!rs.ContainsKey(device.NumberPlate))
					{
						rs.Add(device.NumberPlate, new List<BC39DataModel>());
					}
					BC39DataModel bc39 = new BC39DataModel(lstLost, rs[device.NumberPlate].Count + 1, locations);
					if (bc39.getValid())
					{
						rs[device.NumberPlate].Add(bc39);
					}
					lstLost.Clear();
				}
				needToPack = false;
			}
		}
		return rs;
	}

	public static List<BC39SummaryDataModel> ProcessBC39Summary(Dictionary<string, List<BC39DataModel>> data)
	{
		List<BC39SummaryDataModel> rs = new List<BC39SummaryDataModel>();
		foreach (KeyValuePair<string, List<BC39DataModel>> device in data)
		{
			BC39SummaryDataModel summary = new BC39SummaryDataModel(device);
			if (summary.getValid())
			{
				rs.Add(summary);
			}
		}
		return rs;
	}

	public static List<BC40DataModel> ProcessBC40(string username, DateTime from, DateTime to, string license_plates, string business_units, string manage_departments)
	{
		List<BC40DataModel> rs = new List<BC40DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> bsUnits = (string.IsNullOrEmpty(business_units) ? new List<string>() : business_units.Split(',').ToList());
		List<string> mgnDepartment = (string.IsNullOrEmpty(manage_departments) ? new List<string>() : manage_departments.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (bsUnits.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => bsUnits.Contains(a.User.BusinessUnit)).ToList();
		}
		if (mgnDepartment.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => mgnDepartment.Contains(a.ManageDepartment)).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			Dictionary<string, List<List<ZData>>> driverData = new Dictionary<string, List<List<ZData>>>();
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			if (zdatas.Count > 1)
			{
				List<ZData> lstZdataSpeedGreaterZero = new List<ZData>();
				bool needToPack = false;
				bool isReset = false;
				for (int i = 0; i < zdatas.Count; i++)
				{
					ZData zdata = zdatas[i];
					if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
					{
						if (string.IsNullOrEmpty(zdata.driver_code))
						{
							zdata.driver_code = Constants.UNKNOWN;
						}
						lstZdataSpeedGreaterZero.Add(zdata);
						if (lstZdataSpeedGreaterZero.Count > 0 && zdata.driver_code != lstZdataSpeedGreaterZero.First().driver_code)
						{
							needToPack = true;
							isReset = true;
						}
					}
					else if (zdata.speed == 0.0 && lstZdataSpeedGreaterZero.Count > 0)
					{
						lstZdataSpeedGreaterZero.Add(zdata);
						needToPack = true;
					}
					if (!needToPack && i != zdatas.Count - 1)
					{
						continue;
					}
					if (lstZdataSpeedGreaterZero.Count > 0)
					{
						ZData first = lstZdataSpeedGreaterZero.First();
						if (!driverData.ContainsKey(first.driver_code))
						{
							driverData.Add(first.driver_code, new List<List<ZData>>());
						}
						driverData[first.driver_code].Add(new List<ZData>(lstZdataSpeedGreaterZero));
					}
					lstZdataSpeedGreaterZero.Clear();
					if (isReset)
					{
						lstZdataSpeedGreaterZero.Add(zdata);
						isReset = false;
					}
					needToPack = false;
				}
			}
			foreach (KeyValuePair<string, List<List<ZData>>> item in driverData)
			{
				item.Deconstruct(out var _, out var value);
				List<List<ZData>> datas = value;
				BC40DataModel bc40 = new BC40DataModel(device, datas, rs.Count + 1, locations);
				if (bc40.getValid())
				{
					rs.Add(bc40);
				}
			}
		}
		return rs;
	}

	public static List<BC41DataModel> ProcessBC41(string username, DateTime from, DateTime to, string license_plates, string business_units, string manage_departments)
	{
		List<BC41DataModel> rs = new List<BC41DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> bsUnits = (string.IsNullOrEmpty(business_units) ? new List<string>() : business_units.Split(',').ToList());
		List<string> mgnDepartment = (string.IsNullOrEmpty(manage_departments) ? new List<string>() : manage_departments.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (bsUnits.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => bsUnits.Contains(a.User.BusinessUnit)).ToList();
		}
		if (mgnDepartment.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => mgnDepartment.Contains(a.ManageDepartment)).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			Dictionary<string, List<ZData>> zdatas = MongoCommon.GetZDataFromToASCAsDateDict(device.Id, from, to);
			if (zdatas.Count > 0)
			{
				BC41DataModel bc41 = new BC41DataModel(device, zdatas, rs.Count + 1);
				if (bc41.getValid())
				{
					rs.Add(bc41);
				}
			}
		}
		return rs;
	}

	public static List<BC42DataModel> ProcessBC42(string username, DateTime from, DateTime to, string license_plates, string business_units)
	{
		List<BC42DataModel> rs = new List<BC42DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> bsUnits = (string.IsNullOrEmpty(business_units) ? new List<string>() : business_units.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (bsUnits.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => bsUnits.Contains(a.User.BusinessUnit)).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		foreach (DeviceInfo device in devices)
		{
			Dictionary<string, List<ZData>> dateZdatas = MongoCommon.GetZDataFromToASCAsDateDict(device.Id, from, to);
			foreach (KeyValuePair<string, List<ZData>> item in dateZdatas)
			{
				item.Deconstruct(out var key, out var value);
				string date = key;
				List<ZData> zdatas = value;
				BC42DataModel bc42 = new BC42DataModel(date, device, zdatas, rs.Count + 1);
				if (bc42.getValid())
				{
					rs.Add(bc42);
				}
			}
		}
		return rs;
	}

	public static List<BC43DataModel> ProcessBC43(string username, DateTime from, DateTime to, string license_plates, string driver_codes, int time_driving)
	{
		List<BC43DataModel> rs = new List<BC43DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> drivers = (string.IsNullOrEmpty(driver_codes) ? new List<string>() : driver_codes.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			Dictionary<string, List<ZData>> dateZdatas = MongoCommon.GetZDataFromToASCAsDateDict(device.Id, from, to);
			foreach (KeyValuePair<string, List<ZData>> item in dateZdatas)
			{
				item.Deconstruct(out var key, out var value);
				string date = key;
				List<ZData> zdatas = value;
				List<ZData> lstZdataSpeedGreaterZero = new List<ZData>();
				List<ZData> listZdataStop = new List<ZData>();
				bool needToPack = false;
				bool isChangeDriver = false;
				if (zdatas.Count <= 1)
				{
					continue;
				}
				for (int i = 0; i < zdatas.Count; i++)
				{
					ZData zdata = zdatas[i];
					if (zdata.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
					{
						if (lstZdataSpeedGreaterZero.Count != 0 && lstZdataSpeedGreaterZero.First().driver_code != zdata.driver_code)
						{
							needToPack = true;
							isChangeDriver = true;
						}
						if (listZdataStop.Count != 0)
						{
							listZdataStop.Add(zdata);
							if (listZdataStop.Last().timestamp_utc - listZdataStop.First().timestamp_utc >= Constants.TIME_CHECK_STOP)
							{
								needToPack = true;
							}
							else
							{
								lstZdataSpeedGreaterZero.AddRange(listZdataStop);
								listZdataStop.Clear();
							}
						}
						if (!needToPack)
						{
							lstZdataSpeedGreaterZero.Add(zdata);
						}
					}
					else if (lstZdataSpeedGreaterZero.Count > 0)
					{
						listZdataStop.Add(zdata);
					}
					if (i < zdatas.Count - 1)
					{
						TimeSpan difTime = zdatas[i + 1].timestamp - zdata.timestamp;
						if (difTime > TimeSpan.FromMinutes(15.0))
						{
							needToPack = true;
						}
					}
					if (!needToPack && i != zdatas.Count - 1)
					{
						continue;
					}
					if (lstZdataSpeedGreaterZero.Count > 1)
					{
						long totalTime = lstZdataSpeedGreaterZero.Last().timestamp_utc - lstZdataSpeedGreaterZero.First().timestamp_utc;
						if ((time_driving == 1 && totalTime > Constants.TIME_DRIVING_CONTINUE_4H) || (time_driving == 2 && totalTime < Constants.TIME_DRIVING_CONTINUE_4H) || time_driving == 0)
						{
							BC43DataModel bc43 = new BC43DataModel(date, device, lstZdataSpeedGreaterZero, rs.Count + 1, drivers, locations);
							if (bc43.getValid())
							{
								rs.Add(bc43);
							}
						}
					}
					lstZdataSpeedGreaterZero.Clear();
					listZdataStop.Clear();
					if (isChangeDriver)
					{
						isChangeDriver = false;
					}
					lstZdataSpeedGreaterZero.Add(zdata);
					needToPack = false;
				}
			}
		}
		return rs;
	}

	public static List<BC44DataModel> ProcessBC44(string username, DateTime from, DateTime to, string license_plates, string driver_codes, int time_driving, int report_type)
	{
		List<BC44DataModel> rs = new List<BC44DataModel>();
		Dictionary<string, List<BC44Data>> bc44DataModelTmp = new Dictionary<string, List<BC44Data>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> drivers = (string.IsNullOrEmpty(driver_codes) ? new List<string>() : driver_codes.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas2 = new List<ZData>();
			zdatas2 = ((drivers.Count <= 0) ? MongoCommon.GetZDataFromToASC(device.Id, from, to) : MongoCommon.GetZDataFromToAndDrivers(device.Id, from, to, drivers));
			List<ZData> lstZdataSpeedGreaterZero = new List<ZData>();
			bool isChangeDriver = false;
			bool needToPack = false;
			for (int i = 0; i < zdatas2.Count; i++)
			{
				ZData zdata2 = zdatas2[i];
				if (zdata2.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					if (string.IsNullOrEmpty(zdata2.driver_code))
					{
						zdata2.driver_code = Constants.UNKNOWN;
					}
					lstZdataSpeedGreaterZero.Add(zdata2);
					if (lstZdataSpeedGreaterZero.Count > 0 && zdata2.driver_code != lstZdataSpeedGreaterZero.First().driver_code)
					{
						isChangeDriver = true;
						needToPack = true;
					}
				}
				else if (zdata2.speed == 0.0 && lstZdataSpeedGreaterZero.Count > 0)
				{
					lstZdataSpeedGreaterZero.Add(zdata2);
					needToPack = true;
				}
				if (!needToPack && i != zdatas2.Count - 1)
				{
					continue;
				}
				if (lstZdataSpeedGreaterZero.Count > 0)
				{
					ZData first = lstZdataSpeedGreaterZero.First();
					if (!bc44DataModelTmp.ContainsKey(first.driver_code))
					{
						bc44DataModelTmp.Add(first.driver_code, new List<BC44Data>());
					}
					BC44Data bc46 = new BC44Data(from.ToString("dd/MM/yyyy"), device, lstZdataSpeedGreaterZero, drivers, locations);
					if (bc46.getValid())
					{
						bc44DataModelTmp[first.driver_code].Add(bc46);
					}
				}
				lstZdataSpeedGreaterZero.Clear();
				if (isChangeDriver)
				{
					lstZdataSpeedGreaterZero.Add(zdata2);
					isChangeDriver = false;
				}
				needToPack = false;
			}
		}
		foreach (var (date, zdatas) in bc44DataModelTmp)
		{
			if (report_type == 0 && zdatas.Count > 0)
			{
				long totalTimeDriving2 = zdatas.Sum((BC44Data x) => x.TotalTimeDriving);
				if ((time_driving == 1 && totalTimeDriving2 > Constants.TIME_DRIVING_10H) || (time_driving == 2 && totalTimeDriving2 < Constants.TIME_DRIVING_10H) || time_driving == 0)
				{
					BC44DataModel bc45 = new BC44DataModel(zdatas, totalTimeDriving2, rs.Count + 1, REPORT_TYPE.DRIVER);
					if (bc45.getValid())
					{
						rs.Add(bc45);
					}
				}
			}
			if (report_type != 1 || zdatas.Count <= 0)
			{
				continue;
			}
			Dictionary<string, List<BC44Data>> dataByDriver = (from x in zdatas
				group x by x.LicensePlate).ToDictionary((IGrouping<string, BC44Data> x) => x.Key, (IGrouping<string, BC44Data> x) => x.ToList());
			foreach (KeyValuePair<string, List<BC44Data>> zdata in dataByDriver)
			{
				long totalTimeDriving = zdata.Value.Sum((BC44Data x) => x.TotalTimeDriving);
				if ((time_driving == 1 && totalTimeDriving > Constants.TIME_DRIVING_10H) || (time_driving == 2 && totalTimeDriving < Constants.TIME_DRIVING_10H) || time_driving == 0)
				{
					BC44DataModel bc44 = new BC44DataModel(zdata.Value, totalTimeDriving, rs.Count + 1, REPORT_TYPE.DRIVER_VEHICLE);
					if (bc44.getValid())
					{
						rs.Add(bc44);
					}
				}
			}
		}
		return rs;
	}

	public static List<BC45DataModel> ProcessBC45(string username, DateTime from, DateTime to, string license_plates, string driver_codes, int time_driving, int report_type)
	{
		List<BC45DataModel> rs = new List<BC45DataModel>();
		Dictionary<string, List<BC45Data>> bc45DataModelTmp = new Dictionary<string, List<BC45Data>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		List<string> drivers = (string.IsNullOrEmpty(driver_codes) ? new List<string>() : driver_codes.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		foreach (DeviceInfo device in devices)
		{
			List<ZData> zdatas2 = new List<ZData>();
			zdatas2 = ((drivers.Count <= 0) ? MongoCommon.GetZDataFromToASC(device.Id, from, to) : MongoCommon.GetZDataFromToAndDrivers(device.Id, from, to, drivers));
			List<ZData> lstZdataSpeedGreaterZero = new List<ZData>();
			bool isChangeDriver = false;
			bool needToPack = false;
			for (int i = 0; i < zdatas2.Count; i++)
			{
				ZData zdata2 = zdatas2[i];
				if (zdata2.speed > (double)Constants.MIN_SPEED_FOR_DRIVING)
				{
					if (string.IsNullOrEmpty(zdata2.driver_code))
					{
						zdata2.driver_code = Constants.UNKNOWN;
					}
					lstZdataSpeedGreaterZero.Add(zdata2);
					if (lstZdataSpeedGreaterZero.Count > 0 && zdata2.driver_code != lstZdataSpeedGreaterZero.First().driver_code)
					{
						isChangeDriver = true;
						needToPack = true;
					}
				}
				else if (zdata2.speed == 0.0 && lstZdataSpeedGreaterZero.Count > 0)
				{
					lstZdataSpeedGreaterZero.Add(zdata2);
					needToPack = true;
				}
				if (!needToPack && i != zdatas2.Count - 1)
				{
					continue;
				}
				if (lstZdataSpeedGreaterZero.Count > 1)
				{
					ZData first = lstZdataSpeedGreaterZero.First();
					if (!bc45DataModelTmp.ContainsKey(first.driver_code))
					{
						bc45DataModelTmp.Add(first.driver_code, new List<BC45Data>());
					}
					BC45Data bc47 = new BC45Data(first.timestamp.ToString("dd/MM/yyyy"), device, lstZdataSpeedGreaterZero, drivers, locations);
					if (bc47.getValid())
					{
						bc45DataModelTmp[first.driver_code].Add(bc47);
					}
				}
				lstZdataSpeedGreaterZero.Clear();
				if (isChangeDriver)
				{
					lstZdataSpeedGreaterZero.Add(zdata2);
					isChangeDriver = false;
				}
				needToPack = false;
			}
		}
		foreach (var (_, zdatas) in bc45DataModelTmp)
		{
			if (report_type == 0 && zdatas.Count > 0)
			{
				long total_time_driving2 = zdatas.Sum((BC45Data x) => x.TotalTimeDriving);
				if ((time_driving == 1 && total_time_driving2 > Constants.TIME_DRIVING_48H) || (time_driving == 2 && total_time_driving2 < Constants.TIME_DRIVING_48H) || time_driving == 0)
				{
					BC45DataModel bc46 = new BC45DataModel(zdatas, total_time_driving2, rs.Count + 1, REPORT_TYPE.DRIVER, from.ToString("dd/MM/yyyy") + "-" + to.ToString("dd/MM/yyyy"));
					if (bc46.getValid())
					{
						rs.Add(bc46);
					}
				}
			}
			if (report_type != 1 || zdatas.Count <= 0)
			{
				continue;
			}
			Dictionary<string, List<BC45Data>> dataByDriverVehicle = (from x in zdatas
				group x by x.LicensePlate).ToDictionary((IGrouping<string, BC45Data> x) => x.Key, (IGrouping<string, BC45Data> x) => x.ToList());
			foreach (KeyValuePair<string, List<BC45Data>> zdata in dataByDriverVehicle)
			{
				long total_time_driving = zdata.Value.Sum((BC45Data x) => x.TotalTimeDriving);
				if ((time_driving == 1 && total_time_driving > Constants.TIME_DRIVING_48H) || (time_driving == 2 && total_time_driving < Constants.TIME_DRIVING_48H) || time_driving == 0)
				{
					BC45DataModel bc45 = new BC45DataModel(zdata.Value, total_time_driving, rs.Count + 1, REPORT_TYPE.DRIVER_VEHICLE, from.ToString("dd/MM/yyyy") + "-" + to.ToString("dd/MM/yyyy"));
					if (bc45.getValid())
					{
						rs.Add(bc45);
					}
				}
			}
		}
		return rs;
	}

	public static Dictionary<string, List<BC47DataModel>> ProcessBC47(string username, DateTime from, DateTime to, string? locationIds, string? locationTypeIds, string? license_plates)
	{
		Dictionary<string, List<BC47DataModel>> rs = new Dictionary<string, List<BC47DataModel>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<GeoLocation> locationsSelected = MysqlCommon.GetGeoLocations(locationIds, locationTypeIds);
		foreach (DeviceInfo device in devices)
		{
			bool isCheckIn = false;
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			BC47DataModel tempData = new BC47DataModel();
			GeoLocation inLocation = null;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas.ElementAt(i);
				if (!isCheckIn)
				{
					foreach (GeoLocation location in locationsSelected)
					{
						bool isInLocation2 = false;
						if ("circle" == location.Type)
						{
							Point center2 = location.Points.First();
							isInLocation2 = GeoLocationUtils.isInCircle(center2.Lat, center2.Lng, zdata.latitude, zdata.longitude, location.Radius);
						}
						else
						{
							isInLocation2 = GeoLocationUtils.isInPolygon(zdata.latitude, zdata.longitude, location.Points);
						}
						if (isInLocation2)
						{
							tempData = new BC47DataModel(device, zdata, location.Name);
							inLocation = location;
							isCheckIn = true;
							break;
						}
					}
					continue;
				}
				bool isInLocation = false;
				if ("circle" == inLocation.Type)
				{
					Point center = inLocation.Points.First();
					isInLocation = GeoLocationUtils.isInCircle(center.Lat, center.Lng, zdata.latitude, zdata.longitude, inLocation.Radius);
				}
				else
				{
					isInLocation = GeoLocationUtils.isInPolygon(zdata.latitude, zdata.longitude, inLocation.Points);
				}
				if (!isInLocation)
				{
					BC47DataModel bc47 = tempData.processWithTimeOut(zdata);
					if (!rs.TryGetValue(inLocation.Name, out var list))
					{
						list = new List<BC47DataModel>();
						rs[inLocation.Name] = list;
					}
					list.Add(bc47);
					isCheckIn = false;
				}
			}
		}
		return rs;
	}

	public static List<BC48DataModel> ProcessBC48(string username, DateTime from, DateTime to, string license_plates, int status)
	{
		List<BC48DataModel> rs = new List<BC48DataModel>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return rs;
		}
		List<VitriotoLocation> locations = VitriotoLocation.GetListByUsername(username);
		List<int> lstStatusSelected = ((status == 2) ? new List<int> { 0, 1 } : new List<int> { status });
		foreach (DeviceInfo device in devices)
		{
			List<ZData> lstZdataStatusDoor = new List<ZData>();
			bool needToPack = false;
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (lstStatusSelected.Contains(zdata.input13))
				{
					lstZdataStatusDoor.Add(zdata);
				}
				else if (lstZdataStatusDoor.Count > 0 && lstZdataStatusDoor.First().input13 != zdata.input13)
				{
					lstZdataStatusDoor.Add(zdata);
					needToPack = true;
				}
				if (needToPack || i == zdatas.Count - 1)
				{
					BC48DataModel bc48 = new BC48DataModel(device, lstZdataStatusDoor, rs.Count + 1, locations);
					if (bc48.getValid())
					{
						rs.Add(bc48);
					}
					lstZdataStatusDoor.Clear();
					needToPack = false;
				}
			}
		}
		return rs;
	}

	public static (List<BC35DataModel> rs, List<BC35SummaryModel> summary) ProcessBC35(string username, DateTime from, DateTime to, string license_plates)
	{
		List<BC35DataModel> rs = new List<BC35DataModel>();
		List<BC35SummaryModel> summary = new List<BC35SummaryModel>();
		Dictionary<int, List<TollPrice>> mapTollPrices = new Dictionary<int, List<TollPrice>>();
		List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
		List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
		if (lplates.Count > 0)
		{
			devices = devices.Where((DeviceInfo a) => lplates.Contains(a.Id.ToString())).ToList();
		}
		if (devices.Count == 0)
		{
			return (rs, summary);
		}
		List<TollStation> tollStations = MysqlCommon.GetAllTollStation();
		List<TollStation> tollStationIns = tollStations.Where((TollStation x) => x.StationZoneType == "in").ToList();
		List<TollStation> tollStationOuts = tollStations.Where((TollStation x) => x.StationZoneType == "out").ToList();
		List<TollStation> tollStationDefaults = tollStations.Where((TollStation x) => x.StationZoneType == "default").ToList();
		List<TollStation> tollStationOutOfSelectedIn = new List<TollStation>();
		foreach (DeviceInfo device in devices)
		{
			BC35SummaryModel summaryDevice = new BC35SummaryModel(device.NumberPlate);
			bool needToPack = false;
			bool neddToPackAndAddZdata = false;
			bool isIn = false;
			bool isOut = false;
			List<ZData> zdatas = MongoCommon.GetZDataFromToASC(device.Id, from, to);
			List<ZData> data = new List<ZData>();
			TollStation tollStationStart = null;
			TollStation tollStationEnd = null;
			for (int i = 0; i < zdatas.Count; i++)
			{
				ZData zdata = zdatas[i];
				if (!isIn)
				{
					TollStation tollStation2 = TollStationUtils.isInTollStation(zdata, tollStationIns);
					if (tollStation2 != null)
					{
						TollStation outOfTollStation2 = tollStationOuts.FirstOrDefault((TollStation x) => x.StationZoneName == tollStation2.StationZoneName);
						if (outOfTollStation2 == null)
						{
							tollStationStart = tollStation2;
							data.Add(zdata);
							isIn = true;
							continue;
						}
						double bearingTollStation3 = TollStationUtils.CalculateBearing(tollStation2, outOfTollStation2);
						double bearingDevice3 = TollStationUtils.CalculateBearing(zdata.latitude, zdata.longitude, zdatas[i + 2].latitude, zdatas[i + 1].longitude);
						if (TollStationUtils.IsSameDirection(bearingTollStation3, bearingDevice3))
						{
							tollStationStart = tollStation2;
							data.Add(zdata);
							isIn = true;
						}
						else if (TollStationUtils.IsOppositeDirection(bearingTollStation3, bearingDevice3))
						{
							tollStationEnd = tollStation2;
							isIn = true;
							isOut = true;
						}
						continue;
					}
					tollStation2 = TollStationUtils.isInTollStation(zdata, tollStationDefaults);
					if (tollStation2 != null)
					{
						tollStationStart = tollStation2;
						data.Add(zdata);
						isIn = true;
						continue;
					}
					tollStation2 = TollStationUtils.isInTollStation(zdata, tollStationOuts);
					if (tollStation2 != null)
					{
						TollStation outOfTollStation = tollStationIns.FirstOrDefault((TollStation x) => x.StationZoneName == tollStation2.StationZoneName);
						double bearingTollStation2 = TollStationUtils.CalculateBearing(outOfTollStation, tollStation2);
						double bearingDevice2 = TollStationUtils.CalculateBearing(zdata.latitude, zdata.longitude, zdatas[i + 1].latitude, zdatas[i + 1].longitude);
						if (TollStationUtils.IsSameDirection(bearingTollStation2, bearingDevice2))
						{
							tollStationEnd = tollStation2;
							data.Add(zdata);
							isIn = true;
							isOut = true;
						}
						else if (TollStationUtils.IsOppositeDirection(bearingTollStation2, bearingDevice2))
						{
							tollStationEnd = tollStation2;
							isIn = true;
							isOut = true;
						}
						continue;
					}
				}
				else
				{
					TollStation tollStation = new TollStation();
					if (tollStationStart != null && tollStationStart.StationZoneType == "default")
					{
						tollStation = TollStationUtils.isInTollStation(zdata, tollStationDefaults);
						if (tollStation == null)
						{
							data.Add(zdata);
							needToPack = true;
						}
					}
					if ((tollStationStart != null && tollStationStart.StationZoneType == "in") || (tollStationEnd != null && tollStationEnd.StationZoneType == "out"))
					{
						if (!isOut)
						{
							TollStation tollStationOut2 = TollStationUtils.isInTollStation(zdata, tollStationOuts);
							if (tollStationOut2 != null && tollStationOut2.StationZoneName != tollStationStart.StationZoneName)
							{
								TollStation inOfStation = tollStationIns.FirstOrDefault((TollStation x) => x.StationZoneName == tollStationOut2.StationZoneName);
								if (inOfStation == null)
								{
									tollStationEnd = tollStationOut2;
									isOut = true;
								}
								else
								{
									double bearingTollStation = TollStationUtils.CalculateBearing(tollStationOut2, inOfStation);
									double bearingDevice = TollStationUtils.CalculateBearing(zdata.latitude, zdata.longitude, zdatas[i + 1].latitude, zdatas[i + 1].longitude);
									if (TollStationUtils.IsSameDirection(bearingTollStation, bearingDevice))
									{
										tollStationEnd = tollStationOut2;
										isOut = true;
									}
									else if (TollStationUtils.IsOppositeDirection(bearingTollStation, bearingDevice))
									{
										neddToPackAndAddZdata = true;
									}
								}
							}
						}
						else
						{
							TollStation tollStationOut = TollStationUtils.isInTollStation(zdata, tollStationOuts);
							if (tollStationOut == null)
							{
								data.Add(zdata);
								needToPack = true;
							}
							else
							{
								tollStationEnd = tollStationOut;
							}
						}
					}
					if (neddToPackAndAddZdata)
					{
						List<TollPrice> tollPrices2 = new List<TollPrice>();
						int id2 = tollStationStart.Id;
						if (mapTollPrices.ContainsKey(id2))
						{
							tollPrices2 = mapTollPrices[id2];
						}
						else
						{
							tollPrices2 = MysqlCommon.GetPriceOfTollStationByStationId(id2);
							mapTollPrices.Add(tollStationStart.Id, tollPrices2);
						}
						BC35DataModel bc36 = new BC35DataModel(rs.Count + 1, device, data, tollStationStart, tollStationEnd, tollPrices2);
						rs.Add(bc36);
						summaryDevice.addSummary(bc36);
						tollStationStart = tollStation;
						data.Clear();
						data.Add(zdata);
						neddToPackAndAddZdata = false;
						continue;
					}
				}
				if (needToPack)
				{
					int id = tollStationStart?.Id ?? tollStationEnd.Id;
					List<TollPrice> tollPrices;
					if (mapTollPrices.ContainsKey(id))
					{
						tollPrices = mapTollPrices[id];
					}
					else
					{
						tollPrices = MysqlCommon.GetPriceOfTollStationByStationId(id);
						mapTollPrices.Add(id, tollPrices);
					}
					BC35DataModel bc35 = new BC35DataModel(rs.Count + 1, device, data, tollStationStart, tollStationEnd, tollPrices);
					rs.Add(bc35);
					summaryDevice.addSummary(bc35);
					needToPack = false;
					data.Clear();
					isIn = false;
					isOut = false;
					tollStationStart = null;
					tollStationEnd = null;
				}
			}
			if (tollStationStart != null)
			{
				int id3 = tollStationStart?.Id ?? tollStationEnd.Id;
				List<TollPrice> tollPrices3;
				if (mapTollPrices.ContainsKey(id3))
				{
					tollPrices3 = mapTollPrices[id3];
				}
				else
				{
					tollPrices3 = MysqlCommon.GetPriceOfTollStationByStationId(id3);
					mapTollPrices.Add(id3, tollPrices3);
				}
				BC35DataModel bc37 = new BC35DataModel(rs.Count + 1, device, data, tollStationStart, tollStationEnd, tollPrices3);
				rs.Add(bc37);
				summaryDevice.addSummary(bc37);
			}
			if (zdatas.Count > 0)
			{
				summaryDevice.addDistanceAndInfo(zdatas, device);
				summaryDevice.Total = rs.Count;
				summary.Add(summaryDevice);
			}
		}
		return (rs, summary);
	}
}
