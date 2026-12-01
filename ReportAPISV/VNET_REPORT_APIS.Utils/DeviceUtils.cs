using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Utils;

public class DeviceUtils
{
	public const int STATUS_STOP = 0;

	public const int STATUS_PARKING = 1;

	public const int STATUS_STOP_ENGINE = 2;

	public static int GetStatus(ZData zdata)
	{
		if (zdata.speed == 0.0 && zdata.input10 == 0)
		{
			return 0;
		}
		if (zdata.status == 2)
		{
			return 1;
		}
		if (zdata.speed == 0.0 && zdata.input10 == 1)
		{
			return 2;
		}
		return -1;
	}
}
