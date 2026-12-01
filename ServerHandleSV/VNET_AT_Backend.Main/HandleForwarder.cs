using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace VNET_AT_Backend.Main;

public static class HandleForwarder
{
	private const int FORWARD_TIMEOUT_SECONDS = 10;

	private static readonly HttpClient _httpClient = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(10.0)
	};

	public static void Forward(string route, HttpRequest request)
	{
		string route2 = route;
		if (!HandleForwardState.IsEnabled(route2) || !HandleForwardState.HasDestination())
		{
			return;
		}
		string targetUrl = HandleForwardState.GetBaseUrl() + request.Path + request.QueryString;
		string contentType = (string.IsNullOrEmpty(request.ContentType) ? "application/json" : request.ContentType);
		byte[] bodyBytes = ReadBodySnapshot(request);
		Task.Run(async delegate
		{
			try
			{
				using ByteArrayContent content = new ByteArrayContent(bodyBytes);
				content.Headers.TryAddWithoutValidation("Content-Type", contentType);
				using HttpResponseMessage response = await _httpClient.PostAsync(targetUrl, content);
				if (!response.IsSuccessStatusCode)
				{
					Logger.PrintError($"[Forward] {route2} -> {targetUrl} returned {response.StatusCode}");
				}
			}
			catch (Exception ex)
			{
				Logger.PrintError($"[Forward] {route2} -> {targetUrl} failed: {ex.Message}");
			}
		});
	}

	private static byte[] ReadBodySnapshot(HttpRequest request)
	{
		request.Body.Position = 0L;
		using MemoryStream buffer = new MemoryStream();
		request.Body.CopyTo(buffer);
		request.Body.Position = 0L;
		return buffer.ToArray();
	}
}
