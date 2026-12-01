using System;
using System.Collections.Generic;
using System.Net.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNET_AT_Backend.Connectors;

public class TrackingvnConnect
{
	public enum TrackingvnAPICode
	{
		NOT_LOGIN = -1,
		ERROR = -2,
		NO_DATA = -3,
		PASSWORD_CHANGED = -4,
		INVALID_PARAMETER = -5,
		LOGIN_ERROR = -10,
		USER_LOCKED = -50,
		USER_EXPRIRED = -51,
		USER_ALERT = -52,
		OK = 0
	}

	private static string token = string.Empty;

	private const string ApiUrl = "http://api.tracking.vn";

	public static bool Login()
	{
		try
		{
			using HttpClient client = new HttpClient();
			client.DefaultRequestHeaders.Add("UserName", "lgtcmc");
			client.DefaultRequestHeaders.Add("PassWord", "dss@12345");
			client.DefaultRequestHeaders.Add("DeviceID", "WP");
			HttpResponseMessage response = client.GetAsync("http://api.tracking.vn/users/login").Result;
			if (response.IsSuccessStatusCode)
			{
				string content = response.Content.ReadAsStringAsync().Result;
				JObject jObject = JObject.Parse(content);
				string resultCode = jObject["Code"]?.ToString();
				if (!string.IsNullOrEmpty(resultCode))
				{
					switch (resultCode)
					{
					case "0":
					case "-51":
					case "-52":
						break;
					default:
						Logger.PrintError("TrackingVN login error with APICode: " + resultCode);
						return false;
					}
				}
				string tokenValue = jObject["Result"]?["Token"]?["UserToken"].ToString();
				token = tokenValue ?? string.Empty;
				if (!string.IsNullOrEmpty(token))
				{
					return true;
				}
				Logger.PrintError("TrackingVN login error while parsing token from api response");
				return false;
			}
			Logger.PrintError($"TrackingVN login error with statusCode: {response.StatusCode}");
			return false;
		}
		catch (Exception ex)
		{
			Logger.PrintError("TrackingVN login error: " + ex.Message);
			return false;
		}
	}

	public static List<TrackingvnPackage> GetTrackDetail(List<string> trackNames)
	{
		List<TrackingvnPackage> rs = new List<TrackingvnPackage>();
		using HttpClient client = new HttpClient();
		if (string.IsNullOrEmpty(token) && !Login())
		{
			Logger.PrintError("TrackingVN GetTrackDetail error: Cannot login to get token");
			return rs;
		}
		client.DefaultRequestHeaders.Add("token", token);
		client.DefaultRequestHeaders.Add("DeviceToken", "WP");
		for (int i = 0; i < trackNames.Count; i++)
		{
			string trackName = trackNames[i];
			string url = "http://api.tracking.vn/users/getvehicledetail/?trackName=" + trackName;
			try
			{
				HttpResponseMessage response = client.GetAsync(url).Result;
				if (response.IsSuccessStatusCode)
				{
					string content = response.Content.ReadAsStringAsync().Result;
					JObject jObject = JObject.Parse(content);
					string code = jObject["Code"]?.ToString();
					if (code == "0")
					{
						JToken result = jObject["Result"];
						if (result != null)
						{
							TrackingvnPackage model = JsonConvert.DeserializeObject<TrackingvnPackage>(result.ToString());
							if (model != null)
							{
								model.TrackName = trackName;
								rs.Add(model);
							}
							else
							{
								Logger.PrintError("TrackingVN TrackDetail(" + trackName + "): Mapping to TrackingvnPackage failed.");
							}
						}
						else
						{
							Logger.PrintError("TrackingVN TrackDetail(" + trackName + "): Result is null.");
						}
						continue;
					}
					int statusCode = -999;
					if (int.TryParse(code, out statusCode))
					{
						if (statusCode == -1 || statusCode == -4)
						{
							Login();
						}
					}
					else
					{
						Logger.PrintError("TrackingVN TrackDetail(" + trackName + ") error with API Code " + code);
					}
				}
				else
				{
					Logger.PrintError($"TrackingVN TrackDetail({trackName}) error with StatusCode {response.StatusCode}");
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError("TrackingVN(" + trackName + ") TrackDetail error: " + ex.Message);
			}
		}
		return rs;
	}
}
