using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.Processors.Aithings;
using VNET_AT_Backend.Processors.Concox7878;
using VNET_AT_Backend.Processors.Concox7878.EV04;
using VNET_AT_Backend.Processors.Kafka;
using VNET_AT_Backend.Processors.RabbitMQ;
using VNET_AT_Backend.Processors.VNETGPS.Smbox;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Controllers;

[ApiController]
[EnableCors]
[Route("v1/[controller]")]
public class HandleController : Controller
{
	[HttpPost]
	[Route("kafka")]
	public ActionResult HandleKafkaMessage([FromBody] List<string> messages, [FromQuery] string topic)
	{
		base.Request.EnableBuffering();
		HandleForwarder.Forward("kafka", base.Request);
		try
		{
			DataPool.package_counter += messages.Count;
			if (Program.log_level >= 1)
			{
				string remoteIpAddress = MF.GetClientIp(base.Request.HttpContext);
				if (Program.log_level >= 2)
				{
					Logger.PrintLog($"[{remoteIpAddress}] KAFKA - handled total {messages.Count} message!", ConsoleColor.Magenta);
				}
				else if (messages.Count > 500)
				{
					Logger.PrintLog($"[{remoteIpAddress}] KAFKA - handled total {messages.Count} message!", ConsoleColor.Magenta);
				}
			}
			if (messages.Count > 0)
			{
				DataPool.IncrementLogInfo("KAFKA", messages.Count);
				Stopwatch sw = Stopwatch.StartNew();
				KafkaProcessor.ProcessPackage(topic, messages);
				sw.Stop();
				ApiProcessorTimeStats.Record("KAFKA", sw.ElapsedMilliseconds, messages.Count);
			}
			return Ok();
		}
		catch (Exception ex)
		{
			if (ex.Message.Contains("not logged"))
			{
				return Unauthorized(ex.Message);
			}
			DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR", messages.Count);
			Logger.PrintError("API POST: `v1/handle/kafka?topic=" + topic + "` throw error " + ex.Message);
			return StatusCode(501, ex.Message);
		}
	}

	[HttpPost]
	[Route("kafka/{storage_id:int}")]
	public ActionResult HandleKafkaMessageWithStorageId([FromRoute] int storage_id, [FromBody] List<string> messages, [FromQuery] string topic)
	{
		base.Request.EnableBuffering();
		HandleForwarder.Forward("kafka/{storage_id}", base.Request);
		try
		{
			DataPool.package_counter += messages.Count;
			if (Program.log_level >= 1)
			{
				string remoteIpAddress = MF.GetClientIp(base.Request.HttpContext);
				if (Program.log_level >= 2)
				{
					Logger.PrintLog($"[{remoteIpAddress}] KAFKA - handled total {messages.Count} message!", ConsoleColor.Magenta);
				}
				else if (messages.Count > 500)
				{
					Logger.PrintLog($"[{remoteIpAddress}] KAFKA - handled total {messages.Count} message!", ConsoleColor.Magenta);
				}
			}
			if (messages.Count > 0)
			{
				DataPool.IncrementLogInfo("KAFKA", messages.Count);
				Stopwatch sw = Stopwatch.StartNew();
				KafkaProcessor.ProcessPackage(topic, messages, storage_id);
				sw.Stop();
				ApiProcessorTimeStats.Record("KAFKA", sw.ElapsedMilliseconds, messages.Count);
			}
			return Ok();
		}
		catch (Exception ex)
		{
			if (ex.Message.Contains("not logged"))
			{
				return Unauthorized(ex.Message);
			}
			DataPool.IncrementLogInfo("KAFKA_PARSE_ERROR", messages.Count);
			Logger.PrintError("API POST: `v1/handle/kafka?topic=" + topic + "` throw error " + ex.Message);
			return StatusCode(501, ex.Message);
		}
	}

	[HttpPost]
	[Route("rabbit")]
	public ActionResult HandleRabbitMessage([FromBody] List<string> messages)
	{
		base.Request.EnableBuffering();
		HandleForwarder.Forward("rabbit", base.Request);
		try
		{
			DataPool.package_counter += messages.Count;
			if (Program.log_level >= 1)
			{
				string remoteIpAddress = MF.GetClientIp(base.Request.HttpContext);
				if (Program.log_level >= 2)
				{
					Logger.PrintLog($"[{remoteIpAddress}] RABBIT - handled total {messages.Count} message!", ConsoleColor.Magenta);
				}
				else if (messages.Count > 500)
				{
					Logger.PrintLog($"[{remoteIpAddress}] RABBIT - handled total {messages.Count} message!", ConsoleColor.Magenta);
				}
			}
			List<string> tcp_messages = new List<string>();
			List<string> wetrack_messages = new List<string>();
			List<string> ev04_messages = new List<string>();
			foreach (string message in messages)
			{
				string package = message.Trim();
				if (message.StartsWith("{") && message.EndsWith("}"))
				{
					try
					{
						RabbitTopgpsPacket json = JsonConvert.DeserializeObject<RabbitTopgpsPacket>(message);
						if (json != null && !string.IsNullOrEmpty(json.Model) && !string.IsNullOrEmpty(json.IMEI) && !string.IsNullOrEmpty(json.StrHex))
						{
							package = json.Model + "," + json.IMEI + "," + json.StrHex;
						}
					}
					catch (Exception ex2)
					{
						Logger.PrintError("RabbitMQ TopGps message is not valid JSON: " + message + ". Error: " + ex2.Message);
					}
				}
				if (package.Split(",").Length >= 3)
				{
					if (package.StartsWith("EV04"))
					{
						ev04_messages.Add(package);
					}
					else if (package.StartsWith("WeTrack"))
					{
						wetrack_messages.Add(package);
					}
					else
					{
						tcp_messages.Add(package);
					}
				}
			}
			if (tcp_messages.Count > 0)
			{
				DataPool.IncrementLogInfo("RABBIT", tcp_messages.Count);
				Stopwatch sw3 = Stopwatch.StartNew();
				int notloggeds3 = RabbitProcessor.ProcessPackage(tcp_messages);
				sw3.Stop();
				ApiProcessorTimeStats.Record("RABBIT", sw3.ElapsedMilliseconds, tcp_messages.Count);
				DataPool.IncrementLogInfo("RABBIT_UNDEFINED", notloggeds3);
			}
			if (ev04_messages.Count > 0)
			{
				DataPool.IncrementLogInfo("EV04", ev04_messages.Count);
				Stopwatch sw2 = Stopwatch.StartNew();
				int notloggeds2 = EV04MessageProcessor.ProcessPackage(ev04_messages);
				sw2.Stop();
				ApiProcessorTimeStats.Record("EV04", sw2.ElapsedMilliseconds, ev04_messages.Count);
				DataPool.IncrementLogInfo("EV04_UNDEFINED", notloggeds2);
			}
			if (wetrack_messages.Count > 0)
			{
				DataPool.IncrementLogInfo("WETRACK", wetrack_messages.Count);
				Stopwatch sw = Stopwatch.StartNew();
				int notloggeds = WetrackProcessor.ProcessPackage(wetrack_messages);
				sw.Stop();
				ApiProcessorTimeStats.Record("WETRACK", sw.ElapsedMilliseconds, wetrack_messages.Count);
				DataPool.IncrementLogInfo("WETRACK_UNDEFINED", notloggeds);
			}
			return Ok();
		}
		catch (Exception ex)
		{
			if (ex.Message.Contains("not logged"))
			{
				return Unauthorized(ex.Message);
			}
			Logger.PrintError("API POST: `v1/handle/rabbit` throw error " + ex.Message);
			return StatusCode(501, ex.Message);
		}
	}

	[HttpPost]
	[Route("rabbit-topgps")]
	public ActionResult HandleRabbitTopgpsMessage(List<RabbitTopgpsPacket> messages)
	{
		base.Request.EnableBuffering();
		HandleForwarder.Forward("rabbit-topgps", base.Request);
		try
		{
			DataPool.package_counter += messages.Count;
			if (Program.log_level >= 1)
			{
				string remoteIpAddress = MF.GetClientIp(base.Request.HttpContext);
				if (Program.log_level >= 2)
				{
					Logger.PrintLog($"[{remoteIpAddress}] RABBIT (topgps) - handled total {messages.Count} message!", ConsoleColor.Magenta);
				}
				else if (messages.Count > 500)
				{
					Logger.PrintLog($"[{remoteIpAddress}] RABBIT (topgps) - handled total {messages.Count} message!", ConsoleColor.Magenta);
				}
			}
			List<string> tcp_messages = new List<string>();
			foreach (RabbitTopgpsPacket message in messages)
			{
				string new_message = message.Model + "," + message.IMEI + "," + message.StrHex;
				tcp_messages.Add(new_message);
			}
			if (tcp_messages.Count > 0)
			{
				DataPool.IncrementLogInfo("RABBIT", tcp_messages.Count);
				Stopwatch sw = Stopwatch.StartNew();
				int notloggeds = RabbitProcessor.ProcessPackage(tcp_messages);
				sw.Stop();
				ApiProcessorTimeStats.Record("RABBIT", sw.ElapsedMilliseconds, tcp_messages.Count);
				DataPool.IncrementLogInfo("RABBIT_UNDEFINED", notloggeds);
			}
			return Ok();
		}
		catch (Exception ex)
		{
			if (ex.Message.Contains("not logged"))
			{
				return Unauthorized(ex.Message);
			}
			Logger.PrintError("API POST: `v1/handle/rabbit-topgps` throw error " + ex.Message);
			return StatusCode(501, ex.Message);
		}
	}

	[HttpPost]
	[Route("aithings-history")]
	public ActionResult HandleAithingsHistoryPackage([FromBody] dynamic req)
	{
		base.Request.EnableBuffering();
		HandleForwarder.Forward("aithings-history", base.Request);
		try
		{
			DataPool.IncrementLogInfo("AITHINGS");
			DataPool.package_counter++;
			AithingsPackage package;
			switch ((int)req.package_type)
			{
			case 1:
				package = JsonConvert.DeserializeObject<AIthingsGPSPackage>(req.ToString());
				break;
			case 2:
				package = JsonConvert.DeserializeObject<AithingsGeneralPackage>(req.ToString());
				break;
			case 3:
				package = JsonConvert.DeserializeObject<AithingsMeasurementPackage>(req.ToString());
				break;
			case 4:
				package = JsonConvert.DeserializeObject<AithingsDriverPackage>(req.ToString());
				break;
			case 5:
				package = JsonConvert.DeserializeObject<AithingsSpeedPackage>(req.ToString());
				break;
			default:
				return BadRequest("Invalid or unsupported package type for history");
			}
			if (package == null || string.IsNullOrEmpty(package.imei))
			{
				return BadRequest("Invalid package: missing imei");
			}
			if (!DataPool.deviceImeiMaps.ContainsKey(package.imei))
			{
				return BadRequest("Unknown imei");
			}
			AithingsHistoryPool.Add(package.imei, package);
			return Ok();
		}
		catch (Exception ex)
		{
			Logger.PrintError("API POST: `v1/handle/aithings-history` throw error " + ex.Message);
			return StatusCode(501, ex.Message);
		}
	}

	[HttpPost]
	[Route("aithings-camera")]
	public ActionResult HandleAithingsCameraPackage([FromBody] dynamic req)
	{
		base.Request.EnableBuffering();
		HandleForwarder.Forward("aithings-camera", base.Request);
		try
		{
			DataPool.package_counter++;
			int package_type = (int)req.package_type;
			Stopwatch sw = Stopwatch.StartNew();
			switch (package_type)
			{
			case 1:
			{
				AIthingsGPSPackage gpsPackage = JsonConvert.DeserializeObject<AIthingsGPSPackage>(req.ToString());
				AithingsProcessor.ProcessPackage(gpsPackage);
				break;
			}
			case 2:
			{
				AithingsGeneralPackage generalPackage = JsonConvert.DeserializeObject<AithingsGeneralPackage>(req.ToString());
				AithingsProcessor.ProcessPackage(generalPackage);
				break;
			}
			case 3:
			{
				AithingsMeasurementPackage measurementPackage = JsonConvert.DeserializeObject<AithingsMeasurementPackage>(req.ToString());
				AithingsProcessor.ProcessPackage(measurementPackage);
				break;
			}
			case 4:
			{
				AithingsDriverPackage driverPackage = JsonConvert.DeserializeObject<AithingsDriverPackage>(req.ToString());
				AithingsProcessor.ProcessPackage(driverPackage);
				break;
			}
			case 5:
			{
				AithingsSpeedPackage speedPackage = JsonConvert.DeserializeObject<AithingsSpeedPackage>(req.ToString());
				AithingsProcessor.ProcessPackage(speedPackage);
				break;
			}
			case 6:
			{
				AithingsDriverViolationPackage driverViolationPackage = JsonConvert.DeserializeObject<AithingsDriverViolationPackage>(req.ToString());
				AithingsProcessor.ProcessPackage(driverViolationPackage);
				break;
			}
			default:
				return BadRequest("Invalid package type");
			}
			sw.Stop();
			ApiProcessorTimeStats.Record("AITHINGS", sw.ElapsedMilliseconds, 1);
			return Ok();
		}
		catch (Exception ex)
		{
			if (ex.Message.Contains("not logged"))
			{
				return Unauthorized(ex.Message);
			}
			Logger.PrintError("API POST: `v1/handle/aithings-camera` throw error " + ex.Message);
			return StatusCode(501, ex.Message);
		}
	}

	[HttpPost]
	[Route("aithings")]
	public ActionResult HandleAithingsPackages([FromBody] List<dynamic> reqs)
	{
		base.Request.EnableBuffering();
		HandleForwarder.Forward("aithings", base.Request);
		try
		{
			DataPool.package_counter += reqs.Count;
			string imei = "unknown";
			int processedCount = 0;
			Stopwatch sw = Stopwatch.StartNew();
			foreach (dynamic item in reqs)
			{
				try
				{
					if (item == null)
					{
						continue;
					}
					dynamic val = item.imei == null;
					if (val || item.package_type == null)
					{
						continue;
					}
					imei = (string)item.imei;
					Constants.AithingsPackageType package_type = (Constants.AithingsPackageType)item.package_type;
					switch (package_type)
					{
					case Constants.AithingsPackageType.GPS:
					{
						AIthingsGPSPackage gpsPackage = JsonConvert.DeserializeObject<AIthingsGPSPackage>(item.ToString());
						if (gpsPackage != null)
						{
							AithingsProcessor.ProcessPackage(gpsPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.General:
					{
						AithingsGeneralPackage generalPackage = JsonConvert.DeserializeObject<AithingsGeneralPackage>(item.ToString());
						if (generalPackage != null)
						{
							AithingsProcessor.ProcessPackage(generalPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.Measurement:
					{
						AithingsMeasurementPackage measurementPackage = JsonConvert.DeserializeObject<AithingsMeasurementPackage>(item.ToString());
						if (measurementPackage != null)
						{
							AithingsProcessor.ProcessPackage(measurementPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.Driver:
					{
						AithingsDriverPackage driverPackage = JsonConvert.DeserializeObject<AithingsDriverPackage>(item.ToString());
						if (driverPackage != null)
						{
							AithingsProcessor.ProcessPackage(driverPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.Speed:
					{
						AithingsSpeedPackage speedPackage = JsonConvert.DeserializeObject<AithingsSpeedPackage>(item.ToString());
						if (speedPackage != null)
						{
							AithingsProcessor.ProcessPackage(speedPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.DriverViolation:
					{
						AithingsDriverViolationPackage driverViolationPackage = JsonConvert.DeserializeObject<AithingsDriverViolationPackage>(item.ToString());
						if (driverViolationPackage != null)
						{
							AithingsProcessor.ProcessPackage(driverViolationPackage);
							processedCount++;
						}
						break;
					}
					default:
						Logger.PrintError("Aithings package with IMEI " + imei + " has invalid package type: " + package_type);
						break;
					}
				}
				catch (Exception ex2)
				{
					Logger.PrintError("Aithings package with IMEI " + imei + " throw error: " + ex2.Message);
					DataPool.IncrementLogInfo("AITHINGS_PARSE_ERROR");
				}
			}
			sw.Stop();
			ApiProcessorTimeStats.Record("AITHINGS", sw.ElapsedMilliseconds, processedCount);
			return Ok();
		}
		catch (Exception ex)
		{
			Logger.PrintError("API POST: `v1/handle/aithings` throw error " + ex.Message);
			return StatusCode(501, ex.Message);
		}
	}

	[HttpPost]
	[Route("smbox")]
	public ActionResult HandleSmboxPackages([FromBody] List<dynamic> reqs)
	{
		base.Request.EnableBuffering();
		HandleForwarder.Forward("smbox", base.Request);
		try
		{
			DataPool.package_counter += reqs.Count;
			string imei = "unknown";
			int processedCount = 0;
			Stopwatch sw = Stopwatch.StartNew();
			foreach (dynamic item in reqs)
			{
				try
				{
					if (item == null)
					{
						continue;
					}
					dynamic val = item.imei == null;
					if (val || item.package_type == null)
					{
						continue;
					}
					imei = (string)item.imei;
					JObject itemObj = (JObject)item;
					Constants.AithingsPackageType package_type = (Constants.AithingsPackageType)item.package_type;
					switch (package_type)
					{
					case Constants.AithingsPackageType.GPS:
					{
						AIthingsGPSPackage gpsPackage = itemObj.ToObject<AIthingsGPSPackage>();
						if (gpsPackage != null)
						{
							if (gpsPackage.is_history.HasValue && gpsPackage.is_history.GetValueOrDefault())
							{
								SmboxHistoryPool.Add(gpsPackage.imei, gpsPackage);
								break;
							}
							SmboxProcessor.ProcessPackage(gpsPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.General:
					{
						AithingsGeneralPackage generalPackage = itemObj.ToObject<AithingsGeneralPackage>();
						if (generalPackage != null)
						{
							if (generalPackage.is_history.HasValue && generalPackage.is_history.GetValueOrDefault())
							{
								SmboxHistoryPool.Add(generalPackage.imei, generalPackage);
								break;
							}
							SmboxProcessor.ProcessPackage(generalPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.Measurement:
					{
						AithingsMeasurementPackage measurementPackage = itemObj.ToObject<AithingsMeasurementPackage>();
						if (measurementPackage != null)
						{
							if (measurementPackage.is_history.HasValue && measurementPackage.is_history.GetValueOrDefault())
							{
								SmboxHistoryPool.Add(measurementPackage.imei, measurementPackage);
								break;
							}
							SmboxProcessor.ProcessPackage(measurementPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.Driver:
					{
						AithingsDriverPackage driverPackage = itemObj.ToObject<AithingsDriverPackage>();
						if (driverPackage != null)
						{
							if (driverPackage.is_history.HasValue && driverPackage.is_history.GetValueOrDefault())
							{
								SmboxHistoryPool.Add(driverPackage.imei, driverPackage);
								break;
							}
							SmboxProcessor.ProcessPackage(driverPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.Speed:
					{
						AithingsSpeedPackage speedPackage = itemObj.ToObject<AithingsSpeedPackage>();
						if (speedPackage != null)
						{
							if (speedPackage.is_history.HasValue && speedPackage.is_history.GetValueOrDefault())
							{
								SmboxHistoryPool.Add(speedPackage.imei, speedPackage);
								break;
							}
							SmboxProcessor.ProcessPackage(speedPackage);
							processedCount++;
						}
						break;
					}
					case Constants.AithingsPackageType.DriverViolation:
					{
						AithingsDriverViolationPackage driverViolationPackage = itemObj.ToObject<AithingsDriverViolationPackage>();
						if (driverViolationPackage != null)
						{
							if (driverViolationPackage.is_history.HasValue && driverViolationPackage.is_history.GetValueOrDefault())
							{
								SmboxHistoryPool.Add(driverViolationPackage.imei, driverViolationPackage);
								break;
							}
							SmboxProcessor.ProcessPackage(driverViolationPackage);
							processedCount++;
						}
						break;
					}
					default:
						Logger.PrintError("Smbox package with IMEI " + imei + " has invalid package type: " + package_type);
						break;
					}
				}
				catch (Exception ex2)
				{
					Logger.PrintError("Smbox package with IMEI " + imei + " throw error: " + ex2.Message);
					DataPool.IncrementLogInfo("SMBOX_PARSE_ERROR");
				}
			}
			sw.Stop();
			ApiProcessorTimeStats.Record("SMBOX", sw.ElapsedMilliseconds, processedCount);
			return Ok();
		}
		catch (Exception ex)
		{
			Logger.PrintError("API POST: `v1/handle/smbox` throw error " + ex.Message);
			return StatusCode(501, ex.Message);
		}
	}

	[HttpPost]
	[Route("forward/toggle")]
	public ActionResult ToggleForward([FromBody] ForwardToggleRequest req)
	{
		if (req == null || string.IsNullOrEmpty(req.route))
		{
			return BadRequest("Missing route");
		}
		if (!HandleForwardState.SetEnabled(req.route, req.enabled))
		{
			return BadRequest("Unknown route `" + req.route + "`. Known routes: " + string.Join(", ", HandleForwardState.KNOWN_ROUTES));
		}
		return Ok(new { req.route, req.enabled });
	}

	[HttpGet]
	[Route("forward/status")]
	public ActionResult GetForwardStatus()
	{
		return Ok(new
		{
			baseUrl = HandleForwardState.GetBaseUrl(),
			flags = HandleForwardState.GetFlagsSnapshot()
		});
	}

	[HttpPost]
	[Route("forward/config")]
	public ActionResult SetForwardConfig([FromBody] ForwardConfigRequest req)
	{
		HandleForwardState.SetBaseUrl(req?.baseUrl ?? string.Empty);
		return Ok(new
		{
			baseUrl = HandleForwardState.GetBaseUrl()
		});
	}

	[HttpGet]
	[Route("forward/config")]
	public ActionResult GetForwardConfig()
	{
		return Ok(new
		{
			baseUrl = HandleForwardState.GetBaseUrl()
		});
	}
}
