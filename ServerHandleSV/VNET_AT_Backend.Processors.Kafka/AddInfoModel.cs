using System;
using System.Runtime.InteropServices;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Processors.Kafka;

public class AddInfoModel
{
	private string _originalData;

	private byte[] _originalHexData;

	public bool valid;

	public int acc;

	public int signalStrength;

	public int hdop;

	public uint mileage;

	public int numOfSatellites;

	public Net_GPSEx GpsEx;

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
				int rawsize = Marshal.SizeOf(typeof(Net_GPSEx));
				if (rawsize < _originalHexData.Length)
				{
					int newPosition2 = _originalHexData.Length - rawsize;
					byte[] tmpBuffer2 = new byte[rawsize];
					Array.Copy(_originalHexData, newPosition2, tmpBuffer2, 0, rawsize);
					GpsEx = (Net_GPSEx)MF.RawDeserialize(tmpBuffer2, 0, typeof(Net_GPSEx));
				}
				else if (rawsize > _originalHexData.Length)
				{
					int newPosition = rawsize - _originalHexData.Length;
					byte[] tmpBuffer = new byte[rawsize];
					Array.Copy(_originalHexData, 0, tmpBuffer, newPosition, _originalHexData.Length);
					GpsEx = (Net_GPSEx)MF.RawDeserialize(tmpBuffer, 0, typeof(Net_GPSEx));
				}
				else
				{
					GpsEx = (Net_GPSEx)MF.RawDeserialize(_originalHexData, 0, typeof(Net_GPSEx));
				}
				if (GpsEx != null)
				{
					Array.Reverse(GpsEx.SpeedInfo.historySpeed);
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

	private int ConvertToUInt16(byte[] data)
	{
		Array.Reverse(data);
		return BitConverter.ToUInt16(data, 0);
	}

	private int ConvertToInt32(byte[] data)
	{
		Array.Reverse(data);
		return BitConverter.ToInt32(data, 0);
	}

	private uint ConvertToUInt(byte[] data)
	{
		Array.Reverse(data);
		return BitConverter.ToUInt32(data, 0);
	}
}
