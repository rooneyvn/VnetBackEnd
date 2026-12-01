using System;

namespace VNET_MEDIA_SERVER.Utils;

/// <summary>
/// Tao duong dan /image tra ve cho client. Ma hoa imei/filename de ten co ky tu dac biet
/// (&amp;, #, +, dau cach, tieng Viet) khong lam hong URL.
/// </summary>
public static class ImageUrl
{
	public static string Build(string imei, string fileName)
	{
		return $"/image?imei={Uri.EscapeDataString(imei)}&filename={Uri.EscapeDataString(fileName)}";
	}
}
