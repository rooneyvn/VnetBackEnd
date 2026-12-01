using System;
using System.Runtime.InteropServices;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.Kafka;

public class AddInfoHubModel
{
	private string _originalData;

	private byte[] _originalHexData;

	public bool valid;

	public int acc;

	public int signalStrength;

	public int hdop;

	public uint mileage;

	public int numOfSatellites;

	public Net_GPSExHub GpsEx;

	public string originalData
	{
		get
		{
			return _originalData;
		}
		set
		{
			_originalData = value;
			if (value != null && value != "")
			{
				_originalHexData = ConvertToHex(value);
				int rawsize = Marshal.SizeOf(typeof(Net_GPSExHub));
				if (rawsize < _originalHexData.Length)
				{
					int newPosition2 = _originalHexData.Length - rawsize;
					byte[] tmpBuffer2 = new byte[rawsize];
					Array.Copy(_originalHexData, newPosition2, tmpBuffer2, 0, rawsize);
					GpsEx = (Net_GPSExHub)MF.RawDeserialize(tmpBuffer2, 0, typeof(Net_GPSExHub));
				}
				else if (rawsize > _originalHexData.Length)
				{
					int newPosition = rawsize - _originalHexData.Length;
					byte[] tmpBuffer = new byte[rawsize];
					Array.Copy(_originalHexData, 0, tmpBuffer, newPosition, _originalHexData.Length);
					GpsEx = (Net_GPSExHub)MF.RawDeserialize(tmpBuffer, 0, typeof(Net_GPSExHub));
				}
				else
				{
					GpsEx = (Net_GPSExHub)MF.RawDeserialize(_originalHexData, 0, typeof(Net_GPSExHub));
				}
			}
		}
	}

	private byte[] ConvertToHex(string base64)
	{
		byte[] data = Convert.FromBase64String(base64);
		Array.Reverse(data);
		return data;
	}
}
