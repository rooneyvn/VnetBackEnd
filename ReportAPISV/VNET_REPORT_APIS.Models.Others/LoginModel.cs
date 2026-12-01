using System;
using System.Text;

namespace VNET_REPORT_APIS.Models.Others;

public class LoginModel
{
	public string device_imei { get; set; }

	public string firmware_version { get; set; }

	public int code { get; set; }

	public LoginStatus status { get; set; }

	public int device_family { get; set; }

	public LoginModel(byte[] data)
	{
		device_imei = Convert.ToHexString(data, 12, 8).Substring(0, 15);
		firmware_version = Encoding.UTF8.GetString(data, 20, 8);
		code = BitConverter.ToInt16(data, 28);
		status = (LoginStatus)data[30];
		device_family = data[31];
	}
}
