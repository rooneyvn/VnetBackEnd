using System;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using VNET_AT_Backend.DAO;

namespace VNET_AT_Backend.Controllers;

[ApiController]
[EnableCors]
[Route("v1/[controller]")]
public class PostgisController : ControllerBase
{
	[HttpGet]
	[Route("address")]
	public ActionResult GetAddressFromLatLon(double latitude, double longitude)
	{
		try
		{
			string address = PostgisCommon.TakeAddress(latitude, longitude);
			return Ok(address);
		}
		catch (Exception ex)
		{
			Logger.PrintError("API GET: `v1/postgis/address?` throw error " + ex.Message);
			return Ok(string.Empty);
		}
	}
}
