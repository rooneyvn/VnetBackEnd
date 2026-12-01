using Newtonsoft.Json.Converters;

namespace VNET_AT_Backend;

public class CustomDateTimeConverter : IsoDateTimeConverter
{
	public CustomDateTimeConverter()
	{
		base.DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
	}
}
