using System;
using Microsoft.AspNetCore.Http;
using Wattwurm.Core.Users;

namespace Wattwurm.Web.Authentication;

internal static class SessionCookie
{
	private const string Name = "wattwurm_session";

	public static string? Read(HttpContext context)
	{
		return context.Request.Cookies[Name];
	}

	public static void Write(HttpContext context, string token)
	{
		CookieOptions options = CreateOptions(context);
		options.MaxAge = SessionService.Lifetime;
		context.Response.Cookies.Append(Name, token, options);
	}

	public static void Delete(HttpContext context)
	{
		context.Response.Cookies.Delete(Name, CreateOptions(context));
	}

	private static CookieOptions CreateOptions(HttpContext context)
	{
		return new CookieOptions
		{
			HttpOnly = true,
			SameSite = SameSiteMode.Lax,
			Secure   = IsHttps(context.Request)
		};
	}

	// The app only speaks HTTP. The header can be trusted here, a wrong value only affects the sender's own cookie.
	private static bool IsHttps(HttpRequest request)
	{
		return request.IsHttps || request.Headers["X-Forwarded-Proto"] == Uri.UriSchemeHttps;
	}
}
