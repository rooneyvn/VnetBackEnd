using System;

namespace VNET_AT_Backend.Models.Others;

public class MeasurementModel
{
	public int Input { get; set; }

	public int Input1 { get; set; }

	public int Input2 { get; set; }

	public int Input3 { get; set; }

	public int Input4 { get; set; }

	public int Input5 { get; set; }

	public int Input6 { get; set; }

	public int Input7 { get; set; }

	public int Input8 { get; set; }

	public int Input9 { get; set; }

	public int Input10 { get; set; }

	public int Input11 { get; set; }

	public int Input12 { get; set; }

	public int Input13 { get; set; }

	public int Input14 { get; set; }

	public int Input15 { get; set; }

	public double Odo1 { get; set; }

	public double Odo2 { get; set; }

	public double Odo3 { get; set; }

	public double Odo4 { get; set; }

	public double Odo5 { get; set; }

	public MeasurementModel()
	{
	}

	public MeasurementModel(byte[] data, ref DeviceInfo device)
	{
		string strHex = Convert.ToHexString(data);
		if (!device.PackageTypes.Contains(Constants.PackageType.Measurement))
		{
			device.PackageTypes.Add(Constants.PackageType.Measurement);
		}
		device.Measurement.Input1 = BitConverter.ToUInt16(data, 12);
		device.Measurement.Input1 = ((device.Measurement.Input1 != 65535) ? device.Measurement.Input1 : 0);
		device.Measurement.Input2 = BitConverter.ToUInt16(data, 14);
		device.Measurement.Input2 = ((device.Measurement.Input2 != 65535) ? device.Measurement.Input2 : 0);
		device.Measurement.Input3 = BitConverter.ToUInt16(data, 16);
		device.Measurement.Input3 = ((device.Measurement.Input3 != 65535) ? device.Measurement.Input3 : 0);
		device.Measurement.Input4 = BitConverter.ToUInt16(data, 18);
		device.Measurement.Input4 = ((device.Measurement.Input4 != 65535) ? device.Measurement.Input4 : 0);
		device.Measurement.Input5 = BitConverter.ToUInt16(data, 36);
		device.Measurement.Input5 = ((device.Measurement.Input5 != 65535) ? device.Measurement.Input5 : 0);
		device.Measurement.Input6 = BitConverter.ToUInt16(data, 38);
		device.Measurement.Input6 = ((device.Measurement.Input6 != 65535) ? device.Measurement.Input6 : 0);
		device.Measurement.Input7 = BitConverter.ToUInt16(data, 40);
		device.Measurement.Input7 = ((device.Measurement.Input7 != 65535) ? device.Measurement.Input7 : 0);
	}

	public MeasurementModel Clone()
	{
		return new MeasurementModel
		{
			Input1 = Input1,
			Input2 = Input2,
			Input3 = Input3,
			Input4 = Input4,
			Input5 = Input5,
			Input6 = Input6,
			Input7 = Input7,
			Input8 = Input8,
			Input9 = Input9,
			Input10 = Input10,
			Input11 = Input11,
			Input12 = Input12,
			Input13 = Input13,
			Input14 = Input14,
			Input15 = Input15,
			Odo1 = Odo1,
			Odo2 = Odo2,
			Odo3 = Odo3,
			Odo4 = Odo4,
			Odo5 = Odo5
		};
	}

	public bool IsChanged(MeasurementModel old)
	{
		if (Input1 == old.Input1 && Input2 == old.Input2 && Input3 == old.Input3 && Input4 == old.Input4 && Input5 == old.Input5 && Input6 == old.Input6 && Input7 == old.Input7 && Input8 == old.Input8 && Input9 == old.Input9 && Input10 == old.Input10 && Input11 == old.Input11 && Input12 == old.Input12 && Input13 == old.Input13 && Input14 == old.Input14)
		{
			return Input15 != old.Input15;
		}
		return true;
	}

	public bool IsInputChange(MeasurementModel old)
	{
		if (Input10 == old.Input10 && Input11 == old.Input11 && Input12 == old.Input12)
		{
			return Input13 != old.Input13;
		}
		return true;
	}

	public void UpdateValidFrom(MeasurementModel current)
	{
		if (current.Input1 != 0)
		{
			Input1 = current.Input1;
		}
		if (current.Input2 != 0)
		{
			Input2 = current.Input2;
		}
		if (current.Input3 != 0)
		{
			Input3 = current.Input3;
		}
		if (current.Input4 != 0)
		{
			Input4 = current.Input4;
		}
		if (current.Input5 != 0)
		{
			Input5 = current.Input5;
		}
		if (current.Input6 != 0)
		{
			Input6 = current.Input6;
		}
		if (current.Input7 != 0)
		{
			Input7 = current.Input7;
		}
		if (current.Input8 != 0)
		{
			Input8 = current.Input8;
		}
	}
}
