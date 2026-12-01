using Newtonsoft.Json.Converters;

namespace VNET_REPORT_APIS;

public class CustomDateTimeConverter : IsoDateTimeConverter
{
	public CustomDateTimeConverter()
	{
		((IsoDateTimeConverter)this).DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
	}
}
