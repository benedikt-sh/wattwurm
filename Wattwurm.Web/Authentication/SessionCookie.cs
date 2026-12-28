using System;
using Microsoft.AspNetCore.Http;
using Wattwurm.Core.Users;

namespace Wattwurm.Web.Authentication;

/// <summary>
///		Reads and writes the cookie with the session token.
/// </summary>
internal static class SessionCookie
{
	/// <summary>
	///		The name of the cookie.
	/// </summary>
	private const string Name = "wattwurm_session";

	/// <summary>
	///		Reads the token.
	/// </summary>
	/// <returns>The token, or <c>null</c> if there is no cookie.</returns>
	public static string? Read(HttpContext context)
	{
		return context.Request.Cookies[Name];
	}

	/// <summary>
	///		Stores the token in the browser for the lifetime of a session.
	/// </summary>
	public static void Write(HttpContext context, string token)
	{
		CookieOptions options = CreateOptions(context);
		options.MaxAge = SessionService.Lifetime;
		context.Response.Cookies.Append(Name, token, options);
	}

	/// <summary>
	///		Deletes the cookie from the browser.
	/// </summary>
	public static void Delete(HttpContext context)
	{
		context.Response.Cookies.Delete(Name, CreateOptions(context));
	}

	/// <summary>
	///		Creates the options of the cookie. Scripts cannot read it.
	/// </summary>
	private static CookieOptions CreateOptions(HttpContext context)
	{
		return new CookieOptions
		{
			HttpOnly = true,
			SameSite = SameSiteMode.Lax,
			Secure   = IsHttps(context.Request)
		};
	}

	/// <summary>
	///		Checks whether the browser uses HTTPS, also behind a reverse proxy.
	///		The app only speaks HTTP. The header can be trusted here, because a wrong value only affects the cookie of
	///		the sender.
	/// </summary>
	private static bool IsHttps(HttpRequest request)
	{
		return request.IsHttps || request.Headers["X-Forwarded-Proto"] == Uri.UriSchemeHttps;
	}
}
