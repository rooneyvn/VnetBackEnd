using System;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace VNET_ADDRESS_LOOKUP.Controllers;

[EnableCors]
[ApiController]
[Route("[controller]")]
public class AddressController : Controller
{
	[HttpGet]
	[Route("lookup")]
	public ActionResult LookupByLatLng(double latitude, double longitude)
	{
		try
		{
			var key = (Math.Round(latitude, 4), Math.Round(longitude, 4));
			if (Program.geo_cache.TryGetValue(key, out string cached))
			{
				return Ok(cached);
			}
			string roadName = Program.TakeRoadNameViaPostgis(latitude, longitude);
			// _communeLocator có thể null nếu thiếu file GeoJSON → rơi xuống nhánh dự phòng PostGIS.
			string commune = Program._communeLocator?.FindCommune(latitude, longitude) ?? string.Empty;
			if (!string.IsNullOrEmpty(roadName) && !string.IsNullOrEmpty(commune))
			{
				string fullAddress2 = "Đường " + roadName + ", " + commune;
				Program.AddToCache(key, fullAddress2);
				return Ok(fullAddress2);
			}
			string fullAddress = Program.TakeAddressViaPostgis(latitude, longitude);
			Program.AddToCache(key, fullAddress);
			return Ok(fullAddress);
		}
		catch (Exception ex)
		{
			return BadRequest(ex.Message);
		}
	}
}
