using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace SEHO_RENEW_BACKEND.Middlewares;

public class TokenVerifier
{
	private List<string> whiteList = new List<string>(new string[2] { "/auth/login", "/ping" });

	private RequestDelegate next;

	private bool checkInWhiteList(string route)
	{
		foreach (string white in whiteList)
		{
			if (route.Contains(white))
			{
				return true;
			}
		}
		return false;
	}

	public TokenVerifier(RequestDelegate next)
	{
		this.next = next;
	}

	public async Task InvokeAsync(HttpContext context)
	{
		context.Request.Path.ToString().ToLower();
		await next(context);
	}
}
