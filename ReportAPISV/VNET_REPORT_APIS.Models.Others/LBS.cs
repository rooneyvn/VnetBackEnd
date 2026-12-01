using System;

namespace VNET_REPORT_APIS.Models.Others;

public class LBS
{
	public int net_mcc { get; set; }

	public int net_mnc { get; set; }

	public int net_lac { get; set; }

	public int net_cellid { get; set; }

	public int reserved { get; set; }

	public LBS()
	{
	}

	public LBS(byte[] data)
	{
		net_mcc = BitConverter.ToInt16(data, 12);
		net_lac = BitConverter.ToInt16(data, 14);
		net_cellid = BitConverter.ToInt16(data, 16);
		net_mnc = data[18];
		reserved = data[19];
	}
}
