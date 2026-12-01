using System;
using System.Collections.Generic;
using VNET_MEDIA_SERVER.Models;

namespace VNET_MEDIA_SERVER.Dataflows;

internal class DateDirSummary
{
	public DateTime last_write_utc { get; set; } = DateTime.MinValue;


	public Dictionary<string, LatestImageEntry> latest_by_channel { get; set; } = new Dictionary<string, LatestImageEntry>(StringComparer.Ordinal);

}
