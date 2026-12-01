using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using VNET_MEDIA_SERVER.Exceptions;

namespace VNET_MEDIA_SERVER.Utils;

/// <summary>
/// Bao ve cac endpoint nhay cam (DELETE /image, /debug-scan) bang header X-Api-Key.
/// Neu ADMIN_API_KEY de trong trong config.txt thi khong kiem tra (giu tuong thich ban cu).
/// </summary>
public static class AdminKeyGuard
{
	public const string HEADER_NAME = "X-Api-Key";

	public static void Require(HttpRequest request, SystemConfig config)
	{
		if (string.IsNullOrEmpty(config.admin_api_key))
		{
			return;
		}
		string provided = request.Headers[HEADER_NAME].ToString();
		// So sanh thoi gian co dinh de khong doan duoc khoa qua thoi gian phan hoi
		bool isValid = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), Encoding.UTF8.GetBytes(config.admin_api_key));
		if (!isValid)
		{
			throw new MediaRequestException(401, "Unauthorized");
		}
	}
}
