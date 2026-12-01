using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using VNET_REPORT_APIS.Dao;
using VNET_REPORT_APIS.Models;
using VNET_REPORT_APIS.Models.ReportModel;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Controllers;

[ApiController]
[EnableCors]
[Route("v1/[controller]")]
public class DataController : Controller
{
	[HttpGet]
	[Route("zdata-export")]
	public ActionResult ExportZdata(string license_plate, string from, string to)
	{
		try
		{
			List<DeviceInfo> devices = MysqlCommon.GetListDeviceByLicensePlate(license_plate);
			if (devices.Count == 0)
			{
				return Ok();
			}
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/zdata-export` with parameter from = " + from + " to = " + to);
			}
			string csv_content = ReportUtils.GenerateDeviceDataAsCSV(devices[0].Id, dateFrom, dateTo);
			byte[] bytes = Encoding.UTF8.GetBytes(csv_content);
			return File(bytes, "text/csv", "zdata_" + license_plate + ".csv");
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("devices")]
	public ActionResult GetDeviceByUserId(string username)
	{
		try
		{
			List<DeviceInfo> devices = MysqlCommon.GetSortedListDeviceByUsername(username);
			return Ok(devices);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("drivers")]
	public ActionResult GetDriverByUsername(string username)
	{
		try
		{
			List<VitriotoDriver> drivers = VitriotoDriver.GetDriverByUsername(username);
			return Ok(drivers);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("sensors-temperature")]
	public ActionResult GetSensorTemperatureByUsername(string username, string? license_plates)
	{
		try
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByUsername(username, "temperature");
			List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
			if (lplates.Count > 0)
			{
				sensors = sensors.Where((Sensor a) => lplates.Contains(a.VehiclePlate)).ToList();
			}
			return Ok(sensors);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("sensors-fuel")]
	public ActionResult GetSensorFuelByUsername(string username, string? license_plates)
	{
		try
		{
			List<Sensor> sensors = MysqlCommon.GetSensorByUsername(username, "fuel");
			List<string> lplates = (string.IsNullOrEmpty(license_plates) ? new List<string>() : license_plates.Split(',').ToList());
			if (lplates.Count > 0)
			{
				sensors = sensors.Where((Sensor a) => lplates.Contains(a.VehiclePlate)).ToList();
			}
			return Ok(sensors);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("business-unit")]
	public ActionResult GetBusinessUnitByUsername(string username)
	{
		try
		{
			HashSet<string> businessUnits = MysqlCommon.GetBusinessUnitByUserName(username);
			return Ok(businessUnits);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("manage-department")]
	public ActionResult GetManageDepartmentByUsername(string username)
	{
		try
		{
			HashSet<string> businessUnits = MysqlCommon.GetManageDepartmentByUserName(username);
			return Ok(businessUnits);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc01")]
	public ActionResult BC01(string username, string from, string to, string? license_plates, bool isDelete = false)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc01` with parameter from = " + from + " to = " + to);
			}
			List<BC01DataModel> bc = ReportLogic.ProcessBC01(username, dateFrom, dateTo, license_plates, isDelete);
			ReportTemplate template = new ReportTemplate(bc);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc02")]
	public ActionResult BC02(string username, string from, string to, string? license_plates, int minute_threshold)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc02` with parameter from = " + from + " to = " + to);
			}
			List<BC02DataModel> bc2 = ReportLogic.ProcessBC02(username, dateFrom, dateTo, license_plates, minute_threshold);
			ReportTemplate template = new ReportTemplate(bc2);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc03")]
	public ActionResult BC03(string username, string from, string to, string? license_plates, bool isDelete = false)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc03` with parameter from = " + from + " to = " + to);
			}
			Dictionary<string, Dictionary<string, BC03DataModel>> bc3 = ReportLogic.ProcessBC03(username, dateFrom, dateTo, license_plates, isDelete);
			ReportTemplate template = new ReportTemplate(bc3);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc04")]
	public ActionResult BC04(string username, string from, string to, string license_plate)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc04` with parameter from = " + from + " to = " + to);
			}
			List<BC04DataModel> bc4 = ReportLogic.ProcessBC04(username, dateFrom, dateTo, license_plate);
			ReportTemplate template = new ReportTemplate(bc4);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc05")]
	public ActionResult BC05(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/zdata-export` with parameter from = " + from + " to = " + to);
			}
			List<BC05DataModel> bc5 = ReportLogic.ProcessBC05(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc5);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc06")]
	public ActionResult BC06(string username, string from, string to, string? license_plates, int stop_minute, int stop_engine_minute, int stop_air_minute)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc06` with parameter from = " + from + " to = " + to);
			}
			List<BC06DataModel> bc6 = ReportLogic.ProcessBC06(username, dateFrom, dateTo, license_plates, stop_minute, stop_engine_minute, stop_air_minute);
			ReportTemplate template = new ReportTemplate(bc6);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc07")]
	public ActionResult BC07(string username, string from, string to, string? license_plates, string? start_address, string? end_address, int min_distance, int max_distance)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc07` with parameter from = " + from + " to = " + to);
			}
			List<BC07DataModel> bc7 = ReportLogic.ProcessBC07(username, dateFrom, dateTo, license_plates, start_address, end_address, min_distance, max_distance);
			ReportTemplate template = new ReportTemplate(bc7);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc08")]
	public ActionResult BC08(string username, string from, string to, string? license_plates, int min_minute, string engine_status)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc08` with parameter from = " + from + " to = " + to);
			}
			List<BC08DataModel> bc8 = ReportLogic.ProcessBC08(username, dateFrom, dateTo, license_plates, min_minute, engine_status);
			ReportTemplate template = new ReportTemplate(bc8, engine_status);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc09")]
	public ActionResult BC09(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc09` with parameter from = " + from + " to = " + to);
			}
			List<BC09DataModel> bc9 = ReportLogic.ProcessBC09(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc9);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc10")]
	public ActionResult BC10(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc10` with parameter from = " + from + " to = " + to);
			}
			List<BC10DataModel> bc10 = ReportLogic.ProcessBC10(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc10);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc11")]
	public ActionResult BC11(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc11` with parameter from = " + from + " to = " + to);
			}
			List<BC11DataModel> bc11 = ReportLogic.ProcessBC11(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc11);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc12")]
	public ActionResult BC12(string username, string from, string to, string? license_plates, string? status, string? driver_codes)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc12` with parameter from = " + from + " to = " + to);
			}
			List<BC12DataModel> bc12 = ReportLogic.ProcessBC12(username, dateFrom, dateTo, license_plates, status, driver_codes);
			ReportTemplate template = new ReportTemplate(bc12);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc13")]
	public ActionResult BC13(string username, string from, string to, string? license_plates, int? status = 0)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc13` with parameter from = " + from + " to = " + to);
			}
			List<BC13DataModel> bc13 = ReportLogic.ProcessBC13(username, dateFrom, dateTo, license_plates, status);
			ReportTemplate template = new ReportTemplate(bc13);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc14")]
	public ActionResult BC14(string username, string from, string to, string? license_plate)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc14` with parameter from = " + from + " to = " + to);
			}
			List<BC14DataModel> bc14 = ReportLogic.ProcessBC14(username, dateFrom, dateTo, license_plate);
			ReportTemplate template = new ReportTemplate(bc14);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc15")]
	public ActionResult BC15(string username, string from, string to, string? license_plate)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc15` with parameter from = " + from + " to = " + to);
			}
			List<BC15DataModel> bc15 = ReportLogic.ProcessBC15(username, dateFrom, dateTo, license_plate);
			ReportTemplate template = new ReportTemplate(bc15);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc16")]
	public ActionResult BC16(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc16` with parameter from = " + from + " to = " + to);
			}
			List<BC16DataModel> bc16 = ReportLogic.ProcessBC16(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc16);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc17")]
	public ActionResult BC17(string username, string from, string to, string? license_plates, bool isOver4h)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc17` with parameter from = " + from + " to = " + to);
			}
			List<BC17DataModel> bc17 = ReportLogic.ProcessBC17(username, dateFrom, dateTo, license_plates, isOver4h);
			ReportTemplate template = new ReportTemplate(bc17);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc18")]
	public ActionResult BC18(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc18` with parameter from = " + from + " to = " + to);
			}
			List<BC18DataModel> bc18 = ReportLogic.ProcessBC18(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc18);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc19")]
	public ActionResult BC19(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc19` with parameter from = " + from + " to = " + to);
			}
			List<BC19DataModel> bc19 = ReportLogic.ProcessBC19(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc19);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc20")]
	public ActionResult BC20(string username, string from, string to, string? driver_code)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc20` with parameter from = " + from + " to = " + to);
			}
			List<BC20DataModel> bc20 = ReportLogic.ProcessBC20(username, dateFrom, dateTo, driver_code);
			ReportTemplate template = new ReportTemplate(bc20);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc21")]
	public ActionResult BC21(string username, string from, string to, bool isOver10h, string? license_plates, string? driver_codes)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc21` with parameter from = " + from + " to = " + to);
			}
			List<BC21DataModel> bc21 = ReportLogic.ProcessBC21(username, dateFrom, dateTo, isOver10h, driver_codes, license_plates);
			ReportTemplate template = new ReportTemplate(bc21);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc22")]
	public ActionResult BC22(string username, string from, string to, bool isOver48h, string? license_plates, string? driver_codes)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc22` with parameter from = " + from + " to = " + to);
			}
			List<BC22DataModel> bc22 = ReportLogic.ProcessBC22(username, dateFrom, dateTo, license_plates, driver_codes, isOver48h);
			ReportTemplate template = new ReportTemplate(bc22);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc24/devices")]
	public ActionResult BC24Device(string username, string? license_plate)
	{
		try
		{
			List<BC24Device> bc24 = ReportLogic.ProcessBC24Devices(username, license_plate);
			return Ok(bc24);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc24/fuel-history")]
	public ActionResult BC24FuelHistory(string username, string from, string to, string license_plate, int pageIndex, int pageSize, long sensorId)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc24/fuel-history` with parameter from = " + from + " to = " + to);
			}
			BC24FuelHistoryModel bc24 = ReportLogic.ProcessBC24FuelHistory(username, dateFrom, dateTo, license_plate, pageIndex, pageSize, sensorId);
			return Ok(bc24);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc24/data-chart")]
	public ActionResult BC24DataChart(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc24/data-chart` with parameter from = " + from + " to = " + to);
			}
			List<BC24DataChartModel> bc24DataChart = ReportLogic.ProcessBC24DataChart(username, dateFrom, dateTo, license_plates);
			return Ok(bc24DataChart);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc25")]
	public ActionResult BC25(string username, string from, string to, string? license_plates, bool isDelete = false)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc25` with parameter from = " + from + " to = " + to);
			}
			Dictionary<string, List<BC25DataModel>> bc25 = ReportLogic.ProcessBC25(username, dateFrom, dateTo, license_plates, isDelete);
			ReportTemplate reportTemplate = new ReportTemplate(bc25);
			return Ok(reportTemplate);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc26")]
	public ActionResult BC26(string username, string from, string to, string? license_plates, bool isDelete = false)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc26` with parameter from = " + from + " to = " + to);
			}
			Dictionary<string, List<BC26DataModel>> bc26 = ReportLogic.ProcessBC26(username, dateFrom, dateTo, license_plates, isDelete);
			ReportTemplate reportTemplate = new ReportTemplate(bc26);
			return Ok(reportTemplate);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc27/devices")]
	public ActionResult BC27Device(string username, string? license_plate)
	{
		try
		{
			List<BC24Device> bc24 = ReportLogic.ProcessBC27Devices(username, license_plate);
			return Ok(bc24);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc27")]
	public ActionResult BC27(string username, string from, string to, string? license_plate)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc27` with parameter from = " + from + " to = " + to);
			}
			Dictionary<string, List<BC27DataModel>> bc27 = ReportLogic.ProcessBC27(username, dateFrom, dateTo, license_plate);
			return Ok(bc27);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc28")]
	public ActionResult BC28(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc28` with parameter from = " + from + " to = " + to);
			}
			Dictionary<string, List<BC28DataModel>> bc28 = ReportLogic.ProcessBC28(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc28);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc29")]
	public ActionResult BC29(string username, string from, string to, string? license_plates, long time_stop)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc29` with parameter from = " + from + " to = " + to);
			}
			Dictionary<string, List<BC29DataModel>> bc29 = ReportLogic.ProcessBC29(username, dateFrom, dateTo, license_plates, time_stop);
			ReportTemplate template = new ReportTemplate(bc29);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc34")]
	public ActionResult BC34(string username)
	{
		try
		{
			List<BC34DataModel> bc34 = ReportLogic.ProcessBC34(username);
			ReportTemplate template = new ReportTemplate(bc34);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc35")]
	public ActionResult BC35(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc35` with parameter from = " + from + " to = " + to);
			}
			(List<BC35DataModel>, List<BC35SummaryModel>) bc35 = ReportLogic.ProcessBC35(username, dateFrom, dateTo, license_plates);
			ReportTemplate template = new ReportTemplate(bc35.Item1, bc35.Item2);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc36")]
	public ActionResult BC36(string username, string from, string to, string? license_plates, string? business_units, string? manage_departments)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc36` with parameter from = " + from + " to = " + to);
			}
			List<BC36DataModel> bc36 = ReportLogic.ProcessBC36(username, dateFrom, dateTo, license_plates, business_units, manage_departments);
			ReportTemplate template = new ReportTemplate(bc36);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc37")]
	public ActionResult BC37(string username, string from, string to, string? license_plates, string? business_units, string? manage_departments)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc37` with parameter from = " + from + " to = " + to);
			}
			List<BC37DataModel> bc37 = ReportLogic.ProcessBC37(username, dateFrom, dateTo, license_plates, business_units, manage_departments);
			ReportTemplate template = new ReportTemplate(bc37);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc38")]
	public ActionResult BC38(string username, string from, string to, string? license_plates, string? business_units, string? manage_departments)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc38` with parameter from = " + from + " to = " + to);
			}
			List<BC38DataModel> bc38 = ReportLogic.ProcessBC38(username, dateFrom, dateTo, license_plates, business_units, manage_departments);
			ReportTemplate template = new ReportTemplate(bc38);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc39")]
	public ActionResult BC39(string username, string from, string to, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc39` with parameter from = " + from + " to = " + to);
			}
			Dictionary<string, List<BC39DataModel>> bc39 = ReportLogic.ProcessBC39(username, dateFrom, dateTo, license_plates);
			List<BC39SummaryDataModel> summary = ReportLogic.ProcessBC39Summary(bc39);
			ReportTemplate template = new ReportTemplate(bc39, summary);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc40")]
	public ActionResult BC40(string username, string from, string to, string? license_plates, string? business_units, string? manage_departments)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc40` with parameter from = " + from + " to = " + to);
			}
			List<BC40DataModel> bc40 = ReportLogic.ProcessBC40(username, dateFrom, dateTo, license_plates, business_units, manage_departments);
			ReportTemplate template = new ReportTemplate(bc40);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc41")]
	public ActionResult BC41(string username, string from, string to, string? license_plates, string? business_units, string? manage_departments)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc41` with parameter from = " + from + " to = " + to);
			}
			List<BC41DataModel> bc41 = ReportLogic.ProcessBC41(username, dateFrom, dateTo, license_plates, business_units, manage_departments);
			ReportTemplate template = new ReportTemplate(bc41);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc42")]
	public ActionResult BC42(string username, string from, string to, string? license_plates, string? business_units)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc42` with parameter from = " + from + " to = " + to);
			}
			List<BC42DataModel> bc42 = ReportLogic.ProcessBC42(username, dateFrom, dateTo, license_plates, business_units);
			ReportTemplate template = new ReportTemplate(bc42);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc43")]
	public ActionResult BC43(string username, string from, string to, int time_driving, string? license_plates, string? drivers)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc43` with parameter from = " + from + " to = " + to);
			}
			List<BC43DataModel> bc43 = ReportLogic.ProcessBC43(username, dateFrom, dateTo, license_plates, drivers, time_driving);
			ReportTemplate template = new ReportTemplate(bc43);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc44")]
	public ActionResult BC44(string username, string from, string to, int time_driving, int report_type, string? license_plates, string? drivers)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc44` with parameter from = " + from + " to = " + to);
			}
			List<BC44DataModel> bc44 = ReportLogic.ProcessBC44(username, dateFrom, dateTo, license_plates, drivers, time_driving, report_type);
			ReportTemplate template = new ReportTemplate(bc44);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc45")]
	public ActionResult BC45(string username, string from, string to, int time_driving, int report_type, string? license_plates, string? drivers)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			if ((dateTo - dateFrom).TotalDays > (double)Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)
			{
				Program.WriteLargeRequetQuery(base.Request, "Endpoint `data/bc45` with parameter from = " + from + " to = " + to);
			}
			List<BC45DataModel> bc45 = ReportLogic.ProcessBC45(username, dateFrom, dateTo, license_plates, drivers, time_driving, report_type);
			ReportTemplate template = new ReportTemplate(bc45);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc47")]
	public ActionResult BC47(string username, string from, string to, string? location_ids, string? location_type_ids, string? license_plates)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			Dictionary<string, List<BC47DataModel>> bc47 = ReportLogic.ProcessBC47(username, dateFrom, dateTo, location_ids, location_type_ids, license_plates);
			ReportTemplate template = new ReportTemplate(bc47);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}

	[HttpGet]
	[Route("bc48")]
	public ActionResult BC48(string username, string from, string to, int time_driving, int report_type, string? license_plates, int status)
	{
		try
		{
			DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			DateTime dateTo = DateTime.ParseExact(to, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
			List<BC48DataModel> bc48 = ReportLogic.ProcessBC48(username, dateFrom, dateTo, license_plates, status);
			ReportTemplate template = new ReportTemplate(bc48);
			return Ok(template);
		}
		catch (Exception ex)
		{
			Program.WriteError(ex.ToString());
			return StatusCode(501, ex.Message);
		}
	}
}
