using System;
using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;

namespace VNET_REPORT_APIS.Utils;

public class DeviceDataProcess
{
	public static List<ZData> FilterAnomalousPoints(List<ZData> zdatas)
	{
		if (zdatas == null || zdatas.Count < 2)
		{
			return zdatas ?? new List<ZData>();
		}
		List<ZData> result = new List<ZData>();
		result.Add(zdatas[0]);
		for (int i = 1; i < zdatas.Count; i++)
		{
			ZData prev = result.Last();
			ZData curr = zdatas[i];
			double d = MF.CalcDistance(prev.latitude, prev.longitude, curr.latitude, curr.longitude);
			double timeDiffHours = (curr.timestamp - prev.timestamp).TotalHours;
			if (timeDiffHours > 0.0)
			{
				double impliedSpeed = d / timeDiffHours;
				if (impliedSpeed > Constants.MAX_ACTUAL_SPEED)
				{
					continue;
				}
			}
			if (result.Count >= 2)
			{
				ZData p1 = result[result.Count - 2];
				ZData p2 = prev;
				ZData p3 = curr;
				double d2 = MF.CalcDistance(p1.latitude, p1.longitude, p2.latitude, p2.longitude);
				double d4 = MF.CalcDistance(p2.latitude, p2.longitude, p3.latitude, p3.longitude);
				double d3 = MF.CalcDistance(p1.latitude, p1.longitude, p3.latitude, p3.longitude);
				if (d3 > 0.01 && (d2 + d4) / d3 > 3.0)
				{
					result.RemoveAt(result.Count - 1);
					result.Add(curr);
					continue;
				}
				double bearing12 = MF.CalcBearing(p1.latitude, p1.longitude, p2.latitude, p2.longitude);
				double bearing13 = MF.CalcBearing(p2.latitude, p2.longitude, p3.latitude, p3.longitude);
				double bearingDelta = Math.Abs(bearing12 - bearing13);
				if (bearingDelta > 180.0)
				{
					bearingDelta = 360.0 - bearingDelta;
				}
				if (bearingDelta > 160.0 && d2 > 0.05 && d4 > 0.05)
				{
					result.RemoveAt(result.Count - 1);
					result.Add(curr);
					continue;
				}
			}
			result.Add(curr);
		}
		return result;
	}
}
