using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace VNET_AT_Backend.Main;

public static class HandleForwardState
{
	public const string ROUTE_KAFKA = "kafka";

	public const string ROUTE_KAFKA_WITH_STORAGE = "kafka/{storage_id}";

	public const string ROUTE_RABBIT = "rabbit";

	public const string ROUTE_RABBIT_TOPGPS = "rabbit-topgps";

	public const string ROUTE_AITHINGS_HISTORY = "aithings-history";

	public const string ROUTE_AITHINGS_CAMERA = "aithings-camera";

	public const string ROUTE_AITHINGS = "aithings";

	public const string ROUTE_SMBOX = "smbox";

	public static readonly string[] KNOWN_ROUTES = new string[8] { "kafka", "kafka/{storage_id}", "rabbit", "rabbit-topgps", "aithings-history", "aithings-camera", "aithings", "smbox" };

	private static readonly ConcurrentDictionary<string, bool> _flags = new ConcurrentDictionary<string, bool>(KNOWN_ROUTES.Select((string r) => new KeyValuePair<string, bool>(r, value: false)));

	private static volatile string _baseUrl = string.Empty;

	public static bool IsKnownRoute(string route)
	{
		return _flags.ContainsKey(route);
	}

	public static bool IsEnabled(string route)
	{
		bool enabled;
		return _flags.TryGetValue(route, out enabled) && enabled;
	}

	public static bool SetEnabled(string route, bool enabled)
	{
		if (!IsKnownRoute(route))
		{
			return false;
		}
		_flags[route] = enabled;
		return true;
	}

	public static string GetBaseUrl()
	{
		return _baseUrl;
	}

	public static void SetBaseUrl(string baseUrl)
	{
		_baseUrl = (baseUrl ?? string.Empty).TrimEnd('/');
	}

	public static bool HasDestination()
	{
		return !string.IsNullOrEmpty(_baseUrl);
	}

	public static Dictionary<string, bool> GetFlagsSnapshot()
	{
		return new Dictionary<string, bool>(_flags);
	}
}
