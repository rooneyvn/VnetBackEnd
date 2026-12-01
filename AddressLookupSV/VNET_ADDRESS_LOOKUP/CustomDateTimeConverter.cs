using Newtonsoft.Json.Converters;

namespace VNET_ADDRESS_LOOKUP;

public class CustomDateTimeConverter : IsoDateTimeConverter
{
	public CustomDateTimeConverter()
	{
		base.DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
	}
}
