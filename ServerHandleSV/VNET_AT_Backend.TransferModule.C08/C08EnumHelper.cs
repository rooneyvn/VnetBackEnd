using System;
using System.Reflection;

namespace VNET_AT_Backend.TransferModule.C08;

public static class C08EnumHelper
{
	public static string GetBinaryValue(Enum value)
	{
		return (value.GetType().GetField(value.ToString())?.GetCustomAttribute<BinaryValueAttribute>())?.Binary ?? "Unknown";
	}

	public static C08BusinessType? MapBusinessType(string? carTypeName, string? transportCode)
	{
		string combined = (carTypeName + "|" + transportCode).ToLower();
		if (combined.Contains("taxi"))
		{
			return C08BusinessType.Taxi;
		}
		if (combined.Contains("bus") || combined.Contains("buyt"))
		{
			return C08BusinessType.Bus;
		}
		if (combined.Contains("hop dong") || combined.Contains("contract"))
		{
			return C08BusinessType.Contract;
		}
		if (combined.Contains("du lich") || combined.Contains("tour"))
		{
			return C08BusinessType.Tourism;
		}
		if (combined.Contains("tuyen") || combined.Contains("fixed"))
		{
			return C08BusinessType.FixedRoute;
		}
		if (combined.Contains("tai") || combined.Contains("truck"))
		{
			return C08BusinessType.Truck;
		}
		if (combined.Contains("dau keo") || combined.Contains("trailer"))
		{
			return C08BusinessType.Trailer;
		}
		if (combined.Contains("sieu truong") || combined.Contains("oversized"))
		{
			return C08BusinessType.OversizedLoad;
		}
		return null;
	}

	public static string NullOrValue(string? v)
	{
		if (!string.IsNullOrEmpty(v))
		{
			return v;
		}
		return "null";
	}
}
