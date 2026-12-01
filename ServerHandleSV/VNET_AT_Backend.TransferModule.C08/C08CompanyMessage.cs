namespace VNET_AT_Backend.TransferModule.C08;

public class C08CompanyMessage
{
	public string TaxCode { get; set; } = string.Empty;


	public string TransportBusinessUnit { get; set; } = string.Empty;


	public string Address { get; set; } = string.Empty;


	public string PhoneNumber { get; set; } = string.Empty;


	public long UpdateTime { get; set; }

	public int MessageType { get; set; } = 1;


	public string ProviderID { get; set; } = string.Empty;


	public override string ToString()
	{
		return $"{NullOrValue(TaxCode)}|{NullOrValue(TransportBusinessUnit)}|{NullOrValue(Address)}|{NullOrValue(PhoneNumber)}|{UpdateTime}|{MessageType}|{ProviderID}";
	}

	private static string NullOrValue(string? v)
	{
		if (!string.IsNullOrEmpty(v))
		{
			return v;
		}
		return "null";
	}
}
