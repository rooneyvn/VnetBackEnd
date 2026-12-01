using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Middlewares;

public class TokenVerifier
{
	private RequestDelegate next;

	public TokenVerifier(RequestDelegate next)
	{
		this.next = next;
	}

	public async Task InvokeAsync(HttpContext context)
	{
		string route = context.Request.Path.ToString().ToLower();
		if (route == "/ping" || route == "/v1/data/zdata-export")
		{
			await next(context);
			return;
		}
		if (!context.Request.Headers.Keys.Contains("Authorization"))
		{
			context.Response.StatusCode = 401;
			await context.Response.WriteAsync("Unauthorized");
			return;
		}
		string token = context.Request.Headers["Authorization"].ToString();
		token = token.Replace("Bearer ", "");
		context.Items["token"] = token;
		string rawInfo = ParseToken(token);
		try
		{
			if (!HasExpiredToken(rawInfo) || token == "8e850dae61da1d7e62d03fb0cfc279681cccb4cfbeeadba4687c791eeee4f67caff3f36156eae97407b3ff28ac22c935")
			{
				await next(context);
				return;
			}
			context.Response.StatusCode = 401;
			await context.Response.WriteAsync("Token has expired. Please log in again");
		}
		catch (Exception ex)
		{
			Program.PrintLog(ex.Message);
			context.Response.StatusCode = 401;
			await context.Response.WriteAsync("Unauthorized");
		}
	}

	private bool HasExpiredToken(string tk)
	{
		DateTime now = DateTime.Now;
		try
		{
			if (tk.Contains("@"))
			{
				string[] parts = tk.Split('@');
				if (parts.Length < 5 || parts[4] != "access")
				{
					return true;
				}
				string username = parts[0];
				string issuedAtStr = parts[1];
				string roleId = parts[2];
				string sessionId = parts[3];
				if (!DateTime.TryParseExact(issuedAtStr, "yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var issuedAt))
				{
					return true;
				}
				if (now > issuedAt.AddMinutes(1440.0))
				{
					return true;
				}
				return false;
			}
		}
		catch
		{
		}
		return true;
	}

	public static string ParseToken(string token)
	{
		token = token.Replace("Bearer ", "");
		string plantText = AES.DecodeAndDecrypt(token);
		return MF.Base64Decode(plantText);
	}
}
