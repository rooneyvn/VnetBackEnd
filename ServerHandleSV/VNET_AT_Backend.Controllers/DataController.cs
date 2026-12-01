using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Dynamic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Models;
using VNET_AT_Backend.Models.Vitrioto;

namespace VNET_AT_Backend.Controllers;

[ApiController]
[EnableCors]
[Route("v1/[controller]")]
public class DataController : Controller
{
	[HttpGet]
	[Route("dashboard")]
	public ActionResult GetDashboardData(string username)
	{
		dynamic rs = new DashboardData();
		try
		{
			List<DeviceInfo> devices = new List<DeviceInfo>();
			VitriotoUser user = VitriotoUser.GetByUsername(username);
			if (user.groupid == 1)
			{
				devices = DataPool.listDevices.Values.ToList();
			}
			else
			{
				List<long> device_ids = VitriotoUser.GetDeviceIds(username);
				devices = DataPool.listDevices.Values.Where((DeviceInfo a) => device_ids.Contains(a.Id)).ToList();
			}
			rs = new DashboardData(devices);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `dashboard` throw error " + ex.Message);
		}
		return Ok(rs);
	}

	[HttpGet]
	[Route("dashboard/detail")]
	public ActionResult GetDashboardDataDetail(string username, string target)
	{
		DateTime now = DateTime.UtcNow;
		List<object> rs = new List<object>();
		try
		{
			List<DeviceInfo> devices = new List<DeviceInfo>();
			VitriotoUser user = VitriotoUser.GetByUsername(username);
			if (user.groupid == 1)
			{
				devices = DataPool.listDevices.Values.ToList();
			}
			else
			{
				List<long> device_ids = VitriotoUser.GetDeviceIds(username);
				devices = DataPool.listDevices.Values.Where((DeviceInfo a) => device_ids.Contains(a.Id)).ToList();
			}
			if (target != null)
			{
				switch (target.Length)
				{
				case 13:
					switch (target[0])
					{
					case 'a':
						if (!(target == "active_device"))
						{
							break;
						}
						rs = (from a in devices.Where(delegate(DeviceInfo device)
							{
								if (device.Active == 1 && device.NextPayTime.HasValue)
								{
									double totalDays2 = (device.NextPayTime.Value - now).TotalDays;
									if (totalDays2 > 0.0)
									{
										return true;
									}
									return false;
								}
								return false;
							})
							select a.ToDashboardDetailObject()).ToList();
						break;
					case 's':
						if (target == "stoped_device")
						{
							rs = (from device in devices
								where device.Active == 1 && device.NextPayTime.HasValue && (device.NextPayTime.Value - now).TotalSeconds > 0.0 && ((device.UpdateTimeUTC != 0L && device.General.Status == Constants.DevStatus.STOPPED) ? true : false)
								select device into a
								select a.ToDashboardDetailObject()).ToList();
						}
						break;
					}
					break;
				case 14:
					switch (target[0])
					{
					case 'e':
						if (!(target == "expired_device"))
						{
							break;
						}
						rs = (from a in devices.Where(delegate(DeviceInfo device)
							{
								if (device.Active == 1 && device.NextPayTime.HasValue)
								{
									double totalDays3 = (device.NextPayTime.Value - now).TotalDays;
									if (totalDays3 <= 0.0)
									{
										return true;
									}
									return false;
								}
								return false;
							})
							select a.ToDashboardDetailObject()).ToList();
						break;
					case 'r':
						if (target == "running_device")
						{
							rs = (from device in devices
								where device.Active == 1 && device.NextPayTime.HasValue && (device.NextPayTime.Value - now).TotalSeconds > 0.0 && ((device.UpdateTimeUTC != 0L && device.General.Status == Constants.DevStatus.RUNNING) ? true : false)
								select device into a
								select a.ToDashboardDetailObject()).ToList();
						}
						break;
					case 'p':
						if (target == "parking_device")
						{
							rs = (from device in devices
								where device.Active == 1 && device.NextPayTime.HasValue && (device.NextPayTime.Value - now).TotalSeconds > 0.0 && ((device.UpdateTimeUTC != 0L && device.General.Status == Constants.DevStatus.LOST_GPS) ? true : false)
								select device into a
								select a.ToDashboardDetailObject()).ToList();
						}
						break;
					}
					break;
				case 22:
					if (!(target == "nearing_expired_device"))
					{
						break;
					}
					rs = (from a in devices.Where(delegate(DeviceInfo device)
						{
							if (device.Active == 1 && device.NextPayTime.HasValue)
							{
								double totalDays = (device.NextPayTime.Value - now).TotalDays;
								if (totalDays > 0.0 && totalDays <= 10.0)
								{
									return true;
								}
								return false;
							}
							return false;
						})
						select a.ToDashboardDetailObject()).ToList();
					break;
				case 15:
					if (target == "bad_gprs_device")
					{
						rs = (from device in devices
							where device.Active == 1 && device.NextPayTime.HasValue && (device.NextPayTime.Value - now).TotalSeconds > 0.0 && ((device.UpdateTimeUTC == 0L || device.General.Status == Constants.DevStatus.LOST_GPRS) ? true : false)
							select device into a
							select a.ToDashboardDetailObject()).ToList();
					}
					break;
				case 23:
					if (target == "history_transfer_device")
					{
						rs = (from device in devices
							where device.Active == 1 && device.NextPayTime.HasValue && (device.NextPayTime.Value - now).TotalSeconds > 0.0 && ((device.UpdateTimeUTC != 0L && device.HistoryTransfering == 1) ? true : false)
							select device into a
							select a.ToDashboardDetailObject()).ToList();
					}
					break;
				case 20:
					if (target == "non_connected_device")
					{
						rs = (from device in devices
							where device.Active == 1 && device.NextPayTime.HasValue && (device.NextPayTime.Value - now).TotalSeconds > 0.0 && device.UpdateTimeUTC == 0L
							select device into a
							select a.ToDashboardDetailObject()).ToList();
					}
					break;
				case 16:
				case 17:
				case 18:
				case 19:
				case 21:
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `dashboard` throw error " + ex.Message);
		}
		return Ok(rs);
	}

	[HttpGet]
	[Route("processor-count")]
	public ActionResult GetProcessorCount()
	{
		try
		{
			List<DeviceInfo> devices = DataPool.listDevices.Values.Where((DeviceInfo a) => !string.IsNullOrEmpty(a.processor_model)).ToList();
			var processorCount = (from a in devices
				group a by a.processor_model into g
				select new
				{
					Processor = g.Key,
					Count = g.Count()
				}).ToList();
			return Ok(processorCount);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `processor-count` throw error " + ex.Message);
			return Ok();
		}
	}

	[HttpGet]
	[Route("devices")]
	public ActionResult GetDeviceLastData(long? device_id, string? device_imei, string? vehicle_plate)
	{
		string device_imei2 = device_imei;
		string vehicle_plate2 = vehicle_plate;
		try
		{
			List<DeviceInfo> devices = DataPool.listDevices.Values.ToList();
			if (device_imei2 != null)
			{
				devices = devices.Where((DeviceInfo a) => a.IMEI == device_imei2).ToList();
			}
			if (device_id.HasValue)
			{
				devices = devices.Where((DeviceInfo a) => a.Id == device_id).ToList();
			}
			if (vehicle_plate2 != null)
			{
				devices = devices.Where((DeviceInfo a) => a.NumberPlate == vehicle_plate2).ToList();
			}
			devices = devices.Skip(0).Take(20).ToList();
			return Ok(devices);
		}
		catch (Exception)
		{
			return Ok(new List<object>());
		}
	}

	[HttpGet]
	[Route("devices/recalculate-distance")]
	public ActionResult GetDeviceLastData(long device_id)
	{
		try
		{
			if (DataPool.listDevices.TryGetValue(device_id, out DeviceInfo device))
			{
				device.ReCalculateTodayStats();
				return Ok(device.LastData);
			}
			return Ok();
		}
		catch
		{
			return Ok();
		}
	}

	[HttpGet]
	[Route("device-lastdata/getall")]
	public ActionResult GetAllDeviceLastData()
	{
		string requestUri = $"{base.Request.Path}{base.Request.QueryString}";
		Stopwatch watch = Stopwatch.StartNew();
		try
		{
			List<object> devices = DataPool.listDevices.Values.Select((DeviceInfo a) => a.ToLastDataObject()).ToList();
			watch.Stop();
			return Ok(devices);
		}
		catch (Exception ex)
		{
			watch.Stop();
			Logger.PrintError("API GET: `" + requestUri + "` throw error " + ex.Message);
			return Ok(new List<object>());
		}
	}

	[HttpGet]
	[Route("device-lastdata")]
	public ActionResult GetDeviceLastData(long? user_id, long? device_id, string? check_time)
	{
		string check_time2 = check_time;
		Stopwatch watch = Stopwatch.StartNew();
		string requestUri = $"{base.Request.Path}{base.Request.QueryString}";
		try
		{
			List<DeviceInfo> devices = DataPool.listDevices.Values.ToList();
			if (user_id.HasValue)
			{
				devices = devices.Where((DeviceInfo a) => a.User.Id == user_id).ToList();
			}
			if (device_id.HasValue)
			{
				devices = devices.Where((DeviceInfo a) => a.Id == device_id).ToList();
			}
			if (!string.IsNullOrEmpty(check_time2))
			{
				devices = devices.Where((DeviceInfo a) => DateTime.UnixEpoch.AddSeconds(a.UpdateTimeUTC).AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss")
					.CompareTo(check_time2) > 0).ToList();
			}
			watch.Stop();
			return Ok(devices.Select((DeviceInfo a) => a.ToLastDataObject()));
		}
		catch (Exception ex)
		{
			watch.Stop();
			Logger.PrintError("API GET: `" + requestUri + "` throw error " + ex.Message);
			return Ok(new List<object>());
		}
	}

	[HttpGet]
	[Route("get-device-lastdata")]
	public ActionResult GetDeviceLastDataV2(long? user_id, long? device_id, string? check_time)
	{
		string check_time2 = check_time;
		Stopwatch watch = Stopwatch.StartNew();
		string requestUri = $"{base.Request.Path}{base.Request.QueryString}";
		try
		{
			List<DeviceInfo> devices = DataPool.listDevices.Values.ToList();
			if (user_id.HasValue)
			{
				devices = devices.Where((DeviceInfo a) => a.User.Id == user_id).ToList();
			}
			if (device_id.HasValue)
			{
				devices = devices.Where((DeviceInfo a) => a.Id == device_id).ToList();
			}
			if (!string.IsNullOrEmpty(check_time2))
			{
				devices = devices.Where((DeviceInfo a) => DateTime.UnixEpoch.AddSeconds(a.UpdateTimeUTC).AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss")
					.CompareTo(check_time2) > 0).ToList();
			}
			watch.Stop();
			return Ok(devices.Select((DeviceInfo a) => a.ToLastDataObject(take_address: true)));
		}
		catch (Exception ex)
		{
			watch.Stop();
			Logger.PrintError("API GET: `" + requestUri + "` throw error " + ex.Message);
			return Ok(new List<object>());
		}
	}

	[HttpGet]
	[Route("device-lastdata-by-userid")]
	public ActionResult GetDeviceLastData(long user_id, string? check_time)
	{
		string check_time2 = check_time;
		Stopwatch watch = Stopwatch.StartNew();
		string requestUri = $"{base.Request.Path}{base.Request.QueryString}";
		try
		{
			List<DeviceInfo> devices = DataPool.listDevices.Values.ToList();
			devices = devices.Where((DeviceInfo a) => a.User.Id == user_id).ToList();
			if (!string.IsNullOrEmpty(check_time2))
			{
				devices = devices.Where((DeviceInfo a) => DateTime.UnixEpoch.AddSeconds(a.UpdateTimeUTC).AddHours(7.0).ToString("yyyy-MM-dd HH:mm:ss")
					.CompareTo(check_time2) > 0).ToList();
			}
			watch.Stop();
			return Ok(devices.Select((DeviceInfo a) => a.ToLastDataObject(take_address: true)));
		}
		catch (Exception ex)
		{
			watch.Stop();
			Logger.PrintError("API GET: `" + requestUri + "` throw error " + ex.Message);
			return Ok(new List<object>());
		}
	}

	[HttpPost]
	[Route("device-lastdata")]
	public ActionResult GetDeviceLastData([FromBody] List<long> ids)
	{
		List<long> ids2 = ids;
		Stopwatch watch = Stopwatch.StartNew();
		string requestUri = $"{base.Request.Path}{base.Request.QueryString}";
		try
		{
			List<object> devices = new List<object>();
			if (ids2.Count > 0)
			{
				IEnumerable<DeviceInfo> ds = DataPool.listDevices.Values.Where((DeviceInfo a) => ids2.Contains(a.Id));
				devices = ds.Select((DeviceInfo a) => a.ToLastDataObject()).ToList();
			}
			watch.Stop();
			return Ok(devices);
		}
		catch (Exception ex)
		{
			watch.Stop();
			Logger.PrintError("API GET: `" + requestUri + "` throw error " + ex.Message);
			return Ok(new List<object>());
		}
	}

	[HttpGet]
	[Route("device-lastdata-by-imei")]
	public ActionResult GetDeviceLastDataByimei(string imei)
	{
		string imei2 = imei;
		try
		{
			List<object> devices = (from a in DataPool.listDevices.Values
				where a.IMEI == imei2
				select a.ToLastDataObject()).ToList();
			return Ok(devices);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `v1/device-lastdata` throw error " + ex.Message);
			return Ok(string.Empty);
		}
	}

	[HttpGet]
	[Route("device-by")]
	public ActionResult GetDeviceByimei(long? device_id, string? vehicle_plate, string? imei)
	{
		string vehicle_plate2 = vehicle_plate;
		string imei2 = imei;
		try
		{
			List<DeviceInfo> devices = new List<DeviceInfo>();
			if (device_id.HasValue)
			{
				devices = DataPool.listDevices.Values.Where((DeviceInfo a) => a.Id == device_id.Value).ToList();
			}
			if (vehicle_plate2 != null)
			{
				devices = DataPool.listDevices.Values.Where((DeviceInfo a) => a.NumberPlate == vehicle_plate2 || a.Name == vehicle_plate2).ToList();
			}
			if (imei2 != null)
			{
				devices = DataPool.listDevices.Values.Where((DeviceInfo a) => a.IMEI == imei2).ToList();
			}
			return Ok(devices);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `v1/device-lastdata` throw error " + ex.Message);
			return Ok(string.Empty);
		}
	}

	[HttpGet]
	[Route("devices/vnet-aithings")]
	public ActionResult GetVnetAithingsDevices()
	{
		try
		{
			List<object> devices = (from a in DataPool.listDevices.Values.Where((DeviceInfo a) => a.DevType == "97").OrderBy<DeviceInfo, string>((DeviceInfo a) => (!string.IsNullOrEmpty(a.NumberPlate)) ? a.NumberPlate : a.Name, StringComparer.OrdinalIgnoreCase)
				select a.ToOwnershipInfoObject()).ToList();
			return Ok(devices);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `devices/vnet-aithings` throw error " + ex.Message);
			return Ok(new List<object>());
		}
	}

	[HttpGet]
	[Route("device-maps/by")]
	public ActionResult GetDeviceMapBy(long? device_id, string? vehicle_plate, string? imei)
	{
		string vehicle_plate2 = vehicle_plate;
		string imei2 = imei;
		try
		{
			Dictionary<string, long> rs = new Dictionary<string, long>();
			if (device_id.HasValue)
			{
				rs = DataPool.deviceImeiMaps.Where<KeyValuePair<string, long>>((KeyValuePair<string, long> kvp) => kvp.Value == device_id.Value).ToDictionary((KeyValuePair<string, long> kvp) => kvp.Key, (KeyValuePair<string, long> kvp) => kvp.Value);
			}
			if (vehicle_plate2 != null)
			{
				rs = DataPool.devicePlateMaps.Where<KeyValuePair<string, long>>((KeyValuePair<string, long> kvp) => kvp.Key == vehicle_plate2).ToDictionary((KeyValuePair<string, long> kvp) => kvp.Key, (KeyValuePair<string, long> kvp) => kvp.Value);
			}
			if (imei2 != null)
			{
				rs = DataPool.deviceImeiMaps.Where<KeyValuePair<string, long>>((KeyValuePair<string, long> kvp) => kvp.Key == imei2).ToDictionary((KeyValuePair<string, long> kvp) => kvp.Key, (KeyValuePair<string, long> kvp) => kvp.Value);
			}
			return Ok(rs);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `v1/device-lastdata` throw error " + ex.Message);
			return Ok(string.Empty);
		}
	}

	[HttpGet]
	[Route("device-packages")]
	public ActionResult GetDevicePackages(string imei, string? date = null)
	{
		try
		{
			if (string.IsNullOrEmpty(imei))
			{
				return BadRequest("imei is required.");
			}
			if (!DataPool.deviceImeiMaps.TryGetValue(imei, out var deviceId))
			{
				return Ok("Device with imei " + imei + " not found.");
			}
			if (!DataPool.listDevices.TryGetValue(deviceId, out DeviceInfo device))
			{
				return Ok("Device with id " + deviceId + " not found.");
			}
			DataPool.listDevices[deviceId].ActiveViewLog();
			DateTime targetDate;
			if (string.IsNullOrEmpty(date))
			{
				targetDate = DateTime.UtcNow.AddHours(7.0);
			}
			else if (!DateTime.TryParseExact(date, "yyyy-MM-dd", null, DateTimeStyles.None, out targetDate))
			{
				return BadRequest("date must be in format yyyy-MM-dd.");
			}
			string yyyyMMdd = targetDate.ToString("yyyyMMdd");
			string rootDir = Path.Combine("device-packages");
			if (!Directory.Exists(rootDir))
			{
				return Ok(string.Empty);
			}
			StringBuilder sb = new StringBuilder();
			string processorDir = Path.Combine(rootDir, device.processor_model);
			string filePath = Path.Combine(processorDir, yyyyMMdd, imei + ".txt");
			sb.AppendLine(System.IO.File.ReadAllText(filePath));
			return Content(sb.ToString(), "text/plain");
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `device-packages` throw error " + ex.Message);
			return StatusCode(500, ex.Message);
		}
	}

	[HttpGet]
	[Route("device/set-debug-mode")]
	public ActionResult SetDeviceDebugMode(long? device_id, string? vehicle_plate, string? imei, int debug)
	{
		string vehicle_plate2 = vehicle_plate;
		string imei2 = imei;
		try
		{
			List<DeviceInfo> devices = new List<DeviceInfo>();
			if (device_id.HasValue)
			{
				devices = DataPool.listDevices.Values.Where((DeviceInfo a) => a.Id == device_id.Value).ToList();
			}
			if (vehicle_plate2 != null)
			{
				devices = DataPool.listDevices.Values.Where((DeviceInfo a) => a.NumberPlate == vehicle_plate2 || a.Name == vehicle_plate2).ToList();
			}
			if (imei2 != null)
			{
				devices = DataPool.listDevices.Values.Where((DeviceInfo a) => a.IMEI == imei2).ToList();
			}
			DeviceInfo firstDevice = devices.FirstOrDefault();
			if (firstDevice != null)
			{
				firstDevice.IsLog = debug;
				firstDevice.UpdateDebugMode(debug);
			}
			return Ok(firstDevice);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `v1/device-lastdata` throw error " + ex.Message);
			return Ok(string.Empty);
		}
	}

	[HttpPost]
	[Route("device/logout-driver")]
	public ActionResult LogoutDeviceDriver(string imei)
	{
		string imei2 = imei;
		try
		{
			DeviceInfo device = DataPool.listDevices.Values.FirstOrDefault((DeviceInfo a) => a.IMEI == imei2);
			if (device == null)
			{
				return NotFound();
			}
			string loggedOutDriverLicense = device.Driver.driver_license;
			device.UpdateDriver(string.Empty, string.Empty, string.Empty);
			device.need_to_update = true;
			dynamic rs = new ExpandoObject();
			rs.imei = imei2;
			rs.logged_out_driver_license = loggedOutDriverLicense;
			rs.current_driver_license = device.Driver.driver_license;
			rs.current_driver_name = device.Driver.driver_name;
			return Ok(rs);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API POST: `v1/Data/device/logout-driver` imei=" + imei2 + " throw error " + ex.Message);
			return StatusCode(500);
		}
	}
}
