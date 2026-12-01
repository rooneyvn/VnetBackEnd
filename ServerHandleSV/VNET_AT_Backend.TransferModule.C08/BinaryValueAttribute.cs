using System;

namespace VNET_AT_Backend.TransferModule.C08;

[AttributeUsage(AttributeTargets.Field)]
public class BinaryValueAttribute : Attribute
{
	public string Binary { get; }

	public BinaryValueAttribute(string binary)
	{
		Binary = binary;
	}
}
