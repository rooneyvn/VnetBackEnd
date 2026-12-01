using System.Dynamic;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace VNET_KAFKA_HANDLE.Controllers;

[EnableCors]
[ApiController]
[Route("api/[controller]")]
public class PingController : Controller
{
	[HttpGet]
	public ActionResult Get()
	{
		dynamic rs = new ExpandoObject();
		rs.status = "Running";
		rs.version = Constants.api_version;
		rs.whatnews = Constants.whatnews;
		return Ok(rs);
	}
}
