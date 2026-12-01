using System.Dynamic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using VNET_AT_Backend.TransferModule.C08;

namespace VNET_AT_Backend.Controllers;

[ApiController]
[EnableCors]
[Route("v1/[controller]")]
public class C08Controller : Controller
{
	[HttpGet]
	[Route("status")]
	public ActionResult GetStatus()
	{
		return Ok(C08TransferService.GetStatus());
	}

	[HttpGet]
	[Route("health")]
	public ActionResult GetHealth()
	{
		var (body, httpStatus) = C08TransferService.GetHealth();
		return StatusCode(httpStatus, body);
	}

	[HttpPost]
	[Route("toggle")]
	public ActionResult Toggle([FromQuery] bool enabled)
	{
		(bool applied, string message) tuple = C08TransferService.SetManualOverride(!enabled);
		bool applied = tuple.applied;
		string message = tuple.message;
		dynamic rs = new ExpandoObject();
		rs.applied = applied;
		rs.message = message;
		rs.status = C08TransferService.GetStatus();
		return Ok(rs);
	}

	[HttpPost]
	[Route("resend")]
	public async Task<ActionResult> Resend([FromBody] C08ResendRequest request)
	{
		var (result, httpStatus, message) = await C08TransferService.ResendGshtAsync(request);
		if (result != null)
		{
			return Ok(result);
		}
		dynamic rs = new ExpandoObject();
		rs.message = message;
		return StatusCode(httpStatus, rs);
	}
}
