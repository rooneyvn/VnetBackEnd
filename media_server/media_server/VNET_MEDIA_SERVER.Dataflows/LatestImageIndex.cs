using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VNET_MEDIA_SERVER.DAO;
using VNET_MEDIA_SERVER.Models;
using VNET_MEDIA_SERVER.Utils;

namespace VNET_MEDIA_SERVER.Dataflows;

public class LatestImageIndex
{
	private const long MS_PER_SECOND = 1000L;

	private readonly ConcurrentDictionary<string, ImeiIndexState> _states = new ConcurrentDictionary<string, ImeiIndexState>(StringComparer.Ordinal);

	private readonly ImageStorage _storage;

	private readonly long _ttl_ms;

	public LatestImageIndex(ImageStorage storage, SystemConfig config)
	{
		_storage = storage;
		_ttl_ms = (long)config.latest_cache_seconds * 1000L;
	}

	public IReadOnlyDictionary<string, LatestImageEntry> GetLatestForImei(string imei, string channelFilter)
	{
		string imei2 = imei;
		string channelFilter2 = channelFilter;
		IEnumerable<IReadOnlyDictionary<string, LatestImageEntry>> latestPerBase = _storage.base_dirs.Select((string baseDir) => GetLatestByChannel(Path.Combine(baseDir, imei2)));
		Dictionary<string, LatestImageEntry> merged = MergeLatest(latestPerBase.SelectMany((IReadOnlyDictionary<string, LatestImageEntry> latest) => latest.Values));
		if (string.IsNullOrEmpty(channelFilter2))
		{
			return merged;
		}
		return merged.Where((KeyValuePair<string, LatestImageEntry> pair) => ChannelName.Matches(pair.Key, channelFilter2)).ToDictionary<KeyValuePair<string, LatestImageEntry>, string, LatestImageEntry>((KeyValuePair<string, LatestImageEntry> pair) => pair.Key, (KeyValuePair<string, LatestImageEntry> pair) => pair.Value, StringComparer.Ordinal);
	}

	public IReadOnlyDictionary<string, LatestImageEntry> GetLatestByChannel(string imeiDir)
	{
		ImeiIndexState state = _states.GetOrAdd(imeiDir, (string _) => new ImeiIndexState());
		if (state.TryGetFresh(Environment.TickCount64, _ttl_ms, out IReadOnlyDictionary<string, LatestImageEntry> latest))
		{
			return latest;
		}
		lock (state.sync_root)
		{
			if (state.TryGetFresh(Environment.TickCount64, _ttl_ms, out latest))
			{
				return latest;
			}
			return Refresh(imeiDir, state);
		}
	}

	private IReadOnlyDictionary<string, LatestImageEntry> Refresh(string imeiDir, ImeiIndexState state)
	{
		if (!Directory.Exists(imeiDir))
		{
			_states.TryRemove(imeiDir, out ImeiIndexState _);
			return IndexSnapshot.EMPTY;
		}
		Dictionary<string, DateDirSummary> updated = new Dictionary<string, DateDirSummary>(StringComparer.Ordinal);
		foreach (string dirName in _storage.ListSubdirectoryNames(imeiDir))
		{
			string dirPath = Path.Combine(imeiDir, dirName);
			DateTime lastWriteUtc = _storage.GetLastWriteTimeUtc(dirPath);
			DateDirSummary summary2;
			bool isUnchanged = state.date_dirs.TryGetValue(dirName, out summary2) && summary2.last_write_utc == lastWriteUtc;
			updated[dirName] = (isUnchanged ? summary2 : ScanDateDir(dirPath, lastWriteUtc));
		}
		state.date_dirs = updated;
		Dictionary<string, LatestImageEntry> merged = MergeLatest(updated.Values.SelectMany((DateDirSummary summary) => summary.latest_by_channel.Values));
		state.Publish(new IndexSnapshot
		{
			latest_by_channel = merged,
			refreshed_at_ms = Environment.TickCount64
		});
		return merged;
	}

	private DateDirSummary ScanDateDir(string dirPath, DateTime lastWriteUtc)
	{
		DateDirSummary summary = new DateDirSummary
		{
			last_write_utc = lastWriteUtc
		};
		foreach (string fileName in _storage.ListImageFileNames(dirPath))
		{
			if (ImageFileName.TryGetSortKey(fileName, string.Empty, out string channel, out string sortKey))
			{
				LatestImageEntry candidate = new LatestImageEntry
				{
					file_path = Path.Combine(dirPath, fileName),
					file_name = fileName,
					channel = channel,
					sort_key = sortKey
				};
				summary.latest_by_channel.TryGetValue(channel, out LatestImageEntry current);
				if (candidate.IsNewerThan(current))
				{
					summary.latest_by_channel[channel] = candidate;
				}
			}
		}
		return summary;
	}

	private static Dictionary<string, LatestImageEntry> MergeLatest(IEnumerable<LatestImageEntry> entries)
	{
		Dictionary<string, LatestImageEntry> merged = new Dictionary<string, LatestImageEntry>(StringComparer.Ordinal);
		foreach (LatestImageEntry entry in entries)
		{
			merged.TryGetValue(entry.channel, out var current);
			if (entry.IsNewerThan(current))
			{
				merged[entry.channel] = entry;
			}
		}
		return merged;
	}
}
