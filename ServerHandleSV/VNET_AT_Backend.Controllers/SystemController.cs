using System;
using System.Collections.Generic;
using System.Dynamic;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using VNET_AT_Backend.Main;
using VNET_AT_Backend.TransferModule.C08;

namespace VNET_AT_Backend.Controllers;

[ApiController]
[EnableCors]
[Route("v1/[controller]")]
public class SystemController : Controller
{
	private static readonly string[] HISTORY_POOLS = new string[10] { "AITHINGS", "SMBOX", "KAFKA", "EV04", "PROTRACK", "TCT", "TRACKINGVN", "WETRACK", "RABBIT", "TG102" };

	[HttpGet]
	[Route("status")]
	public ActionResult GetStatus()
	{
		dynamic rs = new ExpandoObject();
		rs.generated_at_utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		rs.app_uptime_seconds = (long)(DateTime.UtcNow - Program.AppStartTimeUtc).TotalSeconds;
		rs.tracked_devices_count = DataPool.listDevices.Count;
		rs.mqtt_connected = !Program.mqtt_disable && Program.mqtt != null && Program.mqtt.connected;
		rs.c08 = C08TransferService.GetStatus();
		rs.processors = ProcessorPacketRateStats.GetAvgPerSecondInLastMinute();
		rs.processing_time_per_1000_packets_ms = ApiProcessorTimeStats.GetAvgMsPer1000InLastMinute();
		rs.tcp_connections = TcpConnectionStats.GetStatus();
		dynamic recalculateDistance = new ExpandoObject();
		recalculateDistance.devices_recalculated_last_hour = DataPool.GetRecentlyRecalculatedDeviceCount();
		rs.recalculate_distance = recalculateDistance;
		rs.history_pools = BuildHistoryPoolStatus();
		return Ok(rs);
	}

	private static Dictionary<string, object> BuildHistoryPoolStatus()
	{
		Dictionary<string, double> rates = HistoryPoolProcessingStats.GetAvgPerSecondInLastMinute();
		Dictionary<string, int> pendingByPool = new Dictionary<string, int>
		{
			["AITHINGS"] = AithingsHistoryPool.GetPendingDeviceCount(),
			["SMBOX"] = SmboxHistoryPool.GetPendingDeviceCount(),
			["KAFKA"] = KafkaHistoryPool.GetPendingDeviceCount(),
			["EV04"] = EV04HistoryPool.GetPendingDeviceCount(),
			["PROTRACK"] = ProtrackHistoryPool.GetPendingDeviceCount(),
			["TCT"] = TCTHistoryPool.GetPendingDeviceCount(),
			["TRACKINGVN"] = TrackingvnHistoryPool.GetPendingDeviceCount(),
			["WETRACK"] = WetrackHistoryPool.GetPendingDeviceCount(),
			["RABBIT"] = RabbitHistoryPool.GetPendingDeviceCount(),
			["TG102"] = TG102HistoryPool.GetPendingDeviceCount()
		};
		Dictionary<string, object> result = new Dictionary<string, object>();
		string[] hISTORY_POOLS = HISTORY_POOLS;
		foreach (string pool in hISTORY_POOLS)
		{
			dynamic entry = new ExpandoObject();
			entry.packets_per_sec_last_min = (rates.TryGetValue(pool, out var rate) ? rate : 0.0);
			entry.pending_devices = pendingByPool[pool];
			result[pool] = (object)entry;
		}
		return result;
	}
}
