using System.Collections.Generic;
using System.Dynamic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace VNET_AT_Backend.Connectors;

public class TCTConnect
{
	public static string api_address = "https://webapi.dientutct.com/api/";

	public static List<TCTDeviceTracking> GetTrackingInfo()
	{
		List<TCTDeviceTracking> devices = new List<TCTDeviceTracking>();
		dynamic body = new ExpandoObject();
		body.CustomerCode = "46349_48";
		body.key = "hAw6Hkd@s7";
		body.IsFuel = true;
		dynamic json = JsonConvert.SerializeObject(body);
		using HttpClient httpClient = new HttpClient();
		httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
		httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", "Basic NDYzNDlfNDg6aEF3NkhrZEBzNw==");
		StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
		HttpResponseMessage response = httpClient.PostAsync(api_address + "gps/tracking", content).Result;
		if (response.IsSuccessStatusCode)
		{
			string responseString = response.Content.ReadAsStringAsync().Result;
			JObject jobject = JObject.Parse(responseString);
			string MessageResult = jobject["MessageResult"]?.ToString() ?? string.Empty;
			if (MessageResult == "Success")
			{
				devices = JsonConvert.DeserializeObject<List<TCTDeviceTracking>>(jobject["Vehicles"].ToString()) ?? new List<TCTDeviceTracking>();
			}
			else
			{
				Logger.PrintError("TCTConnect.GetTrackingInfo() throw error: " + MessageResult);
			}
		}
		else
		{
			Logger.PrintError($"TCTConnect.GetTrackingInfo() throw error: {response.StatusCode} - {response.ReasonPhrase}");
		}
		return devices;
	}
}
