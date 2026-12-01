using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using VNET_AT_Backend.DAO;
using VNET_AT_Backend.Models.Others;

namespace VNET_AT_Backend.Connectors;

public class GoogleGeoAPI
{
	private static readonly HttpClient _httpClient = new HttpClient();

	private const string API_URL = "https://www.googleapis.com/geolocation/v1/geolocate";

	private static string _apiKey = string.Empty;

	public static Dictionary<string, GeolocationCache> _cache = new Dictionary<string, GeolocationCache>();

	public static void Initialize(string apiKey)
	{
		_apiKey = apiKey;
		LoadCache();
	}

	public static void LoadCache()
	{
		_cache = MysqlCommon.LoadGeolocationCache();
	}

	public static async Task<GeolocationResult?> GetLocationFromWiFiAsync(List<WiFiAP> wifiList)
	{
		if (string.IsNullOrEmpty(_apiKey))
		{
			Logger.PrintError("[GoogleGeoAPI] API key not configured");
			return null;
		}
		if (wifiList == null || wifiList.Count == 0)
		{
			return null;
		}
		try
		{
			GeolocationRequest request = new GeolocationRequest
			{
				considerIp = false,
				wifiAccessPoints = wifiList.Select((WiFiAP w) => new WiFiAccessPointRequest
				{
					macAddress = w.MacAddress,
					signalStrength = w.SignalStrength,
					channel = 0
				}).ToList()
			};
			return await SendRequestAsync(request);
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GoogleGeoAPI] WiFi positioning error: " + ex.Message);
			return null;
		}
	}

	public static async Task<GeolocationResult?> GetLocationFromLBSAsync(LBS lbs)
	{
		if (string.IsNullOrEmpty(_apiKey))
		{
			Logger.PrintError("[GoogleGeoAPI] API key not configured");
			return null;
		}
		if (lbs == null || lbs.net_cellid == 0)
		{
			return null;
		}
		try
		{
			GeolocationRequest request = new GeolocationRequest
			{
				considerIp = false,
				cellTowers = new List<CellTowerRequest>
				{
					new CellTowerRequest
					{
						cellId = lbs.net_cellid,
						locationAreaCode = lbs.net_lac,
						mobileCountryCode = lbs.net_mcc,
						mobileNetworkCode = lbs.net_mnc,
						signalStrength = lbs.signal
					}
				}
			};
			return await SendRequestAsync(request);
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GoogleGeoAPI] LBS positioning error: " + ex.Message);
			return null;
		}
	}

	public static async Task<GeolocationResult?> GetLocationAsync(List<WiFiAP>? wifiList, LBS? lbs)
	{
		if (string.IsNullOrEmpty(_apiKey))
		{
			Logger.PrintError("[GoogleGeoAPI] API key not configured");
			return null;
		}
		try
		{
			string cacheType = "combined";
			string cacheKey = string.Empty;
			if (wifiList != null && wifiList.Count > 0 && lbs != null && lbs.net_cellid != 0)
			{
				cacheKey = GeolocationCache.GenerateCombinedCacheKey(wifiList, lbs);
				cacheType = "combined";
			}
			else if (wifiList != null && wifiList.Count > 0)
			{
				cacheKey = GeolocationCache.GenerateWiFiCacheKey(wifiList);
				cacheType = "wifi";
			}
			else if (lbs != null && lbs.net_cellid != 0)
			{
				cacheKey = GeolocationCache.GenerateLBSCacheKey(lbs);
				cacheType = "lbs";
			}
			if (!string.IsNullOrEmpty(cacheKey) && _cache.TryGetValue(cacheKey, out GeolocationCache cached))
			{
				Logger.PrintLog($"[GoogleGeoAPI] Cache HIT for {cacheType}: {cached}", ConsoleColor.Cyan);
				Task.Run(delegate
				{
					MysqlCommon.IncrementCacheHitCount(cacheKey);
				});
				return new GeolocationResult
				{
					Latitude = cached.Latitude,
					Longitude = cached.Longitude,
					Accuracy = cached.Accuracy,
					Success = true
				};
			}
			Logger.PrintLog("[GoogleGeoAPI] Cache MISS for " + cacheType + ", calling API...", ConsoleColor.Yellow);
			GeolocationRequest request = new GeolocationRequest
			{
				considerIp = false
			};
			if (wifiList != null && wifiList.Count > 0)
			{
				request.wifiAccessPoints = wifiList.Select((WiFiAP w) => new WiFiAccessPointRequest
				{
					macAddress = w.MacAddress,
					signalStrength = w.SignalStrength,
					channel = 0
				}).ToList();
			}
			if (lbs != null && lbs.net_cellid != 0)
			{
				request.cellTowers = new List<CellTowerRequest>
				{
					new CellTowerRequest
					{
						cellId = lbs.net_cellid,
						locationAreaCode = lbs.net_lac,
						mobileCountryCode = lbs.net_mcc,
						mobileNetworkCode = lbs.net_mnc,
						signalStrength = lbs.signal
					}
				};
			}
			if ((request.wifiAccessPoints == null || request.wifiAccessPoints.Count == 0) && (request.cellTowers == null || request.cellTowers.Count == 0))
			{
				return null;
			}
			GeolocationResult result = await SendRequestAsync(request);
			if (result != null && result.Success && !string.IsNullOrEmpty(cacheKey))
			{
				string inputData = JsonConvert.SerializeObject(new
				{
					wifi = wifiList,
					lbs = lbs
				});
				Task.Run(delegate
				{
					if (MysqlCommon.UpsertGeolocationCache(cacheType, cacheKey, inputData, result.Latitude, result.Longitude, result.Accuracy))
					{
						_cache[cacheKey] = new GeolocationCache
						{
							CacheType = cacheType,
							CacheKey = cacheKey,
							InputData = inputData,
							Latitude = result.Latitude,
							Longitude = result.Longitude,
							Accuracy = result.Accuracy,
							HitCount = 1,
							CreatedAt = DateTime.Now,
							UpdatedAt = DateTime.Now
						};
						Logger.PrintLog($"[GoogleGeoAPI] Cached new {cacheType} location: {result}", ConsoleColor.Green);
					}
				});
			}
			return result;
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GoogleGeoAPI] Combined positioning error: " + ex.Message);
			return null;
		}
	}

	private static async Task<GeolocationResult?> SendRequestAsync(GeolocationRequest request)
	{
		_ = 2;
		try
		{
			string url = "https://www.googleapis.com/geolocation/v1/geolocate?key=" + _apiKey;
			string jsonContent = JsonConvert.SerializeObject(request, new JsonSerializerSettings
			{
				NullValueHandling = NullValueHandling.Ignore
			});
			StringContent content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
			HttpResponseMessage response = await _httpClient.PostAsync(url, content);
			if (response.IsSuccessStatusCode)
			{
				GeolocationResponse result = JsonConvert.DeserializeObject<GeolocationResponse>(await response.Content.ReadAsStringAsync());
				if (result?.location != null)
				{
					return new GeolocationResult
					{
						Latitude = result.location.lat,
						Longitude = result.location.lng,
						Accuracy = result.accuracy,
						Success = true
					};
				}
			}
			else
			{
				string errorBody = await response.Content.ReadAsStringAsync();
				Logger.PrintError($"[GoogleGeoAPI] API error: {response.StatusCode} - {errorBody}");
			}
			return null;
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GoogleGeoAPI] Request error: " + ex.Message);
			return null;
		}
	}

	public static GeolocationResult? GetLocation(List<WiFiAP>? wifiList, LBS? lbs)
	{
		try
		{
			return GetLocationAsync(wifiList, lbs).GetAwaiter().GetResult();
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GoogleGeoAPI] GetLocation error: " + ex.Message);
			return null;
		}
	}

	public static void TestGeolocation()
	{
		Console.WriteLine("\n========================================");
		Console.WriteLine("Google Geolocation API Test");
		Console.WriteLine("========================================\n");
		if (string.IsNullOrEmpty(_apiKey))
		{
			Logger.PrintError("[Test] Google Geolocation API key is not configured!");
			Logger.PrintError("[Test] Please set GOOGLE_GEO_API_KEY in config.txt");
			return;
		}
		Logger.PrintLog("[Test] API Key configured: " + _apiKey.Substring(0, Math.Min(10, _apiKey.Length)) + "...", ConsoleColor.Green);
		Console.WriteLine("\n--- Test 1: WiFi Positioning ---");
		List<WiFiAP> testWifi = new List<WiFiAP>
		{
			new WiFiAP("A", "4C:12:E8:A9:F8:18", -61),
			new WiFiAP("B", "4C:12:E8:DC:15:89", -76),
			new WiFiAP("C", "7C:7B:68:12:03:83", -76)
		};
		Logger.PrintLog($"[Test] Testing with {testWifi.Count} WiFi access points:", ConsoleColor.Cyan);
		foreach (WiFiAP wifi in testWifi)
		{
			Console.WriteLine($"  - {wifi.MacAddress} ({wifi.SignalStrength} dBm)");
		}
		try
		{
			GeolocationResult wifiResult = GetLocation(testWifi, null);
			if (wifiResult != null && wifiResult.Success)
			{
				Logger.PrintLog("[Test] ✓ WiFi positioning successful!", ConsoleColor.Green);
				Console.WriteLine($"  Latitude:  {wifiResult.Latitude:F6}");
				Console.WriteLine($"  Longitude: {wifiResult.Longitude:F6}");
				Console.WriteLine($"  Accuracy:  {wifiResult.Accuracy:F1} meters");
			}
			else
			{
				Logger.PrintError("[Test] ✗ WiFi positioning failed - No result returned");
			}
		}
		catch (Exception ex3)
		{
			Logger.PrintError("[Test] ✗ WiFi positioning error: " + ex3.Message);
		}
		Console.WriteLine("\n--- Test 2: LBS (Cell Tower) Positioning ---");
		LBS testLbs = new LBS
		{
			net_mcc = 452,
			net_mnc = 2,
			net_lac = 1138,
			net_cellid = 29108491,
			signal = -72
		};
		Logger.PrintLog("[Test] Testing with LBS data:", ConsoleColor.Cyan);
		Console.WriteLine($"  MCC: {testLbs.net_mcc} (Country: Vietnam)");
		Console.WriteLine($"  MNC: {testLbs.net_mnc}");
		Console.WriteLine($"  LAC: {testLbs.net_lac}");
		Console.WriteLine($"  CellID: {testLbs.net_cellid}");
		Console.WriteLine($"  Signal: {testLbs.signal} dBm");
		try
		{
			GeolocationResult lbsResult = GetLocation(null, testLbs);
			if (lbsResult != null && lbsResult.Success)
			{
				Logger.PrintLog("[Test] ✓ LBS positioning successful!", ConsoleColor.Green);
				Console.WriteLine($"  Latitude:  {lbsResult.Latitude:F6}");
				Console.WriteLine($"  Longitude: {lbsResult.Longitude:F6}");
				Console.WriteLine($"  Accuracy:  {lbsResult.Accuracy:F1} meters");
			}
			else
			{
				Logger.PrintError("[Test] ✗ LBS positioning failed - No result returned");
			}
		}
		catch (Exception ex2)
		{
			Logger.PrintError("[Test] ✗ LBS positioning error: " + ex2.Message);
		}
		Console.WriteLine("\n--- Test 3: Combined WiFi + LBS Positioning ---");
		Logger.PrintLog("[Test] Testing with both WiFi and LBS data (best accuracy):", ConsoleColor.Cyan);
		try
		{
			GeolocationResult combinedResult = GetLocation(testWifi, testLbs);
			if (combinedResult != null && combinedResult.Success)
			{
				Logger.PrintLog("[Test] ✓ Combined positioning successful!", ConsoleColor.Green);
				Console.WriteLine($"  Latitude:  {combinedResult.Latitude:F6}");
				Console.WriteLine($"  Longitude: {combinedResult.Longitude:F6}");
				Console.WriteLine($"  Accuracy:  {combinedResult.Accuracy:F1} meters");
			}
			else
			{
				Logger.PrintError("[Test] ✗ Combined positioning failed - No result returned");
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("[Test] ✗ Combined positioning error: " + ex.Message);
		}
		Console.WriteLine("\n========================================");
		Console.WriteLine("Test Complete");
		Console.WriteLine("========================================\n");
	}
}
