using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace VNET_AT_Backend.Controllers;

[ApiController]
[EnableCors]
[Route("v1/[controller]")]
public class MongoController : Controller
{
}
