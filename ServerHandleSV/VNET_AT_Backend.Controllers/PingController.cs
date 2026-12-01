using System.Dynamic;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace VNET_AT_Backend.Controllers;

[EnableCors]
[ApiController]
[Route("[controller]")]
public class PingController : Controller
{
	[HttpGet]
	[Route("server-status")]
	public ActionResult GetServerStatus()
	{
		dynamic rs = new ExpandoObject();
		rs.status = "Running";
		rs.version = Constants.APP_VERSION;
		rs.whatnews = Constants.APP_WHATNEWS;
		return Ok(rs);
	}

	[HttpGet]
	public IActionResult Get()
	{
		dynamic rs = new ExpandoObject();
		rs.status = "Running";
		rs.version = Constants.APP_VERSION;
		rs.whatnews = Constants.APP_WHATNEWS;
		return Ok(rs);
	}
}
