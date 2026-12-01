using System;
using VNET_MEDIA_SERVER.Models;

namespace VNET_MEDIA_SERVER.Utils;

public static class VnTime
{
	public static long ToUnixUtc(DateTime vnLocalTime)
	{
		return new DateTimeOffset(DateTime.SpecifyKind(vnLocalTime, DateTimeKind.Unspecified), MediaConstants.VN_UTC_OFFSET).ToUnixTimeSeconds();
	}
}
