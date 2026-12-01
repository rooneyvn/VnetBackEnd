using System;
using System.Collections.Generic;
using VNET_MEDIA_SERVER.Models;

namespace VNET_MEDIA_SERVER.Dataflows;

internal class ImeiIndexState
{
	private volatile IndexSnapshot? snapshot;

	public object sync_root { get; } = new object();


	public Dictionary<string, DateDirSummary> date_dirs { get; set; } = new Dictionary<string, DateDirSummary>(StringComparer.Ordinal);


	public void Publish(IndexSnapshot value)
	{
		snapshot = value;
	}

	public bool TryGetFresh(long nowMs, long ttlMs, out IReadOnlyDictionary<string, LatestImageEntry> latest)
	{
		IndexSnapshot current = snapshot;
		bool isFresh = current != null && nowMs - current.refreshed_at_ms < ttlMs;
		latest = (isFresh ? current.latest_by_channel : IndexSnapshot.EMPTY);
		return isFresh;
	}
}
