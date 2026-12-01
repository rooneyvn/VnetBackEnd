using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VNET_MEDIA_SERVER.Utils;

public class SystemConfig
{
	public const string CONFIG_FILE_NAME = "config.txt";

	private const char KEY_VALUE_SEPARATOR = '=';

	private const char LIST_SEPARATOR = ',';

	private const string COMMENT_PREFIX = "#";

	public string listen_url { get; set; } = "http://0.0.0.0:5556";


	public List<string> media_base_dirs { get; set; } = new List<string> { "/data/media/images", "/data/media1/images" };


	public string video_base_dir { get; set; } = "/data/media/qcvn-videos";


	public int video_stable_seconds { get; set; } = 30;


	public int latest_cache_seconds { get; set; } = 10;


	public int lastphoto_max_parallelism { get; set; } = 8;


	public bool use_x_accel_redirect { get; set; }

	public string x_accel_prefix { get; set; } = "/internal-files";


	public string log_level { get; set; } = "Information";


	public int request_stats_interval_seconds { get; set; } = 10;


	public string log_color { get; set; } = "auto";

	/// <summary>Khoa bao ve DELETE /image va /debug-scan (header X-Api-Key). Rong = khong kiem tra (nhu ban cu).</summary>
	public string admin_api_key { get; set; } = string.Empty;

	/// <summary>So ngay toi da cua khoang from..to trong /images. 0 = khong gioi han.</summary>
	public int images_max_days { get; set; } = 366;


	public static SystemConfig Load(string filePath)
	{
		SystemConfig config = new SystemConfig();
		if (!File.Exists(filePath))
		{
			Console.WriteLine("[SystemConfig] Khong thay " + filePath + ", dung cau hinh mac dinh");
			return config;
		}
		Dictionary<string, string> values = ReadKeyValues(filePath);
		config.Apply(values);
		return config;
	}

	private static Dictionary<string, string> ReadKeyValues(string filePath)
	{
		Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		string[] array = File.ReadAllLines(filePath);
		foreach (string rawLine in array)
		{
			string line = rawLine.Trim();
			if (line.Length != 0 && !line.StartsWith("#"))
			{
				int separatorIndex = line.IndexOf('=');
				if (separatorIndex > 0)
				{
					values[line.Substring(0, separatorIndex).Trim()] = line.Substring(separatorIndex + 1).Trim();
				}
			}
		}
		return values;
	}

	private void Apply(Dictionary<string, string> values)
	{
		if (values.TryGetValue("LISTEN_URL", out string listenUrl))
		{
			listen_url = listenUrl;
		}
		if (values.TryGetValue("MEDIA_BASE_DIRS", out string baseDirs))
		{
			media_base_dirs = SplitList(baseDirs);
		}
		if (values.TryGetValue("VIDEO_BASE_DIR", out string videoDir))
		{
			video_base_dir = videoDir;
		}
		if (values.TryGetValue("VIDEO_STABLE_SECONDS", out string stableSeconds) && int.TryParse(stableSeconds, out var stable))
		{
			video_stable_seconds = Math.Max(0, stable);
		}
		if (values.TryGetValue("LATEST_CACHE_SECONDS", out string cacheSeconds) && int.TryParse(cacheSeconds, out var seconds))
		{
			latest_cache_seconds = Math.Max(0, seconds);
		}
		if (values.TryGetValue("LASTPHOTO_MAX_PARALLELISM", out string parallelism) && int.TryParse(parallelism, out var degree))
		{
			lastphoto_max_parallelism = Math.Max(1, degree);
		}
		if (values.TryGetValue("USE_X_ACCEL_REDIRECT", out string useXAccel) && bool.TryParse(useXAccel, out var enabled))
		{
			use_x_accel_redirect = enabled;
		}
		if (values.TryGetValue("X_ACCEL_PREFIX", out string xAccelPrefix))
		{
			x_accel_prefix = xAccelPrefix.TrimEnd('/');
		}
		if (values.TryGetValue("LOG_LEVEL", out string logLevel))
		{
			log_level = logLevel;
		}
		if (values.TryGetValue("REQUEST_STATS_INTERVAL_SECONDS", out string statsInterval) && int.TryParse(statsInterval, out var statsSeconds))
		{
			request_stats_interval_seconds = Math.Max(0, statsSeconds);
		}
		if (values.TryGetValue("LOG_COLOR", out string logColor))
		{
			log_color = logColor;
		}
		if (values.TryGetValue("ADMIN_API_KEY", out string adminApiKey))
		{
			admin_api_key = adminApiKey;
		}
		if (values.TryGetValue("IMAGES_MAX_DAYS", out string maxDaysText) && int.TryParse(maxDaysText, out var maxDays))
		{
			images_max_days = Math.Max(0, maxDays);
		}
	}

	private static List<string> SplitList(string value)
	{
		return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
	}
}
