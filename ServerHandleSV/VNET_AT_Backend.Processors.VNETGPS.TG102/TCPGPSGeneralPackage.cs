using System.Linq;

namespace VNET_AT_Backend.Processors.VNETGPS.TG102;

public class TCPGPSGeneralPackage : TG102Package
{
	public TCPGPSPackage gps_package { get; set; }

	public TCPGeneralPackage general_package { get; set; }

	public TCPGPSGeneralPackage(byte[] data)
		: base(data)
	{
		gps_package = new TCPGPSPackage(data);
		general_package = new TCPGeneralPackage(data.Skip(18).Take(data.Length - 18).ToArray());
	}
}
