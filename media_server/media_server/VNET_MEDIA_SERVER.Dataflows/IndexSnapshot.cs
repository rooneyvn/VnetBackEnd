using System;
using System.Collections.Generic;
using VNET_MEDIA_SERVER.Models;

namespace VNET_MEDIA_SERVER.Dataflows;

internal class IndexSnapshot
{
	public static readonly IReadOnlyDictionary<string, LatestImageEntry> EMPTY = new Dictionary<string, LatestImageEntry>(StringComparer.Ordinal);

	public IReadOnlyDictionary<string, LatestImageEntry> latest_by_channel { get; set; } = EMPTY;


	public long refreshed_at_ms { get; set; }
}
