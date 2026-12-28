using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Wattwurm.Core.Users;

namespace Wattwurm.Web.Authentication;

/// <summary>
///		Signs users in with the session from their cookie.
///		Does not use the base class of ASP.NET Core, because that also starts the data protection with keys on disk.
/// </summary>
internal class SessionAuthenticationHandler(SessionService sessions)
	: IAuthenticationHandler
{
	/// <summary>
	///		The name under which the handler is registered.
	/// </summary>
	public const string Scheme = "Session";

	/// <summary>
	///		The current request.
	/// </summary>
	private HttpContext _context = null!;

	/// <summary>
	///		The result for the current request, so that the session is only read once.
	/// </summary>
	private Task<AuthenticateResult>? _result;

	/// <inheritdoc />
	public Task InitializeAsync(AuthenticationScheme scheme, HttpContext context)
	{
		_context = context;

		return Task.CompletedTask;
	}

	/// <inheritdoc />
	public Task<AuthenticateResult> AuthenticateAsync()
	{
		return _result ??= ReadSessionAsync();
	}

	/// <summary>
	///		Sends users without a session to the sign-in page.
	/// </summary>
	public Task ChallengeAsync(AuthenticationProperties? properties)
	{
		// htmx would follow a redirect and put the sign-in page into the current page.
		if (_context.Request.Headers.ContainsKey("HX-Request"))
		{
			_context.Response.StatusCode             = StatusCodes.Status401Unauthorized;
			_context.Response.Headers["HX-Redirect"] = SignInEndpoints.SignInPath;
		}
		else
		{
			_context.Response.Redirect(SignInEndpoints.SignInPath);
		}

		return Task.CompletedTask;
	}

	/// <summary>
	///		Rejects users whose role is not sufficient.
	/// </summary>
	public Task ForbidAsync(AuthenticationProperties? properties)
	{
		_context.Response.StatusCode = StatusCodes.Status403Forbidden;

		return Task.CompletedTask;
	}

	/// <summary>
	///		Reads the session and renews the cookie if the session was extended.
	/// </summary>
	private async Task<AuthenticateResult> ReadSessionAsync()
	{
		if (SessionCookie.Read(_context) is not { } token)
		{
			return AuthenticateResult.NoResult();
		}

		Session? session = await sessions.FindAsync(token);
		if (session is null)
		{
			return AuthenticateResult.Fail("The session does not exist or has expired.");
		}

		if (session.IsExtended)
		{
			SessionCookie.Write(_context, token);
		}

		// Otherwise the back button still shows the pages after signing out.
		_context.Response.Headers.CacheControl = "no-store";

		return AuthenticateResult.Success(new AuthenticationTicket(CreatePrincipal(session), Scheme));
	}

	/// <summary>
	///		Creates the user for ASP.NET Core with the name and the role.
	/// </summary>
	private static ClaimsPrincipal CreatePrincipal(Session session)
	{
		return new ClaimsPrincipal(new ClaimsIdentity(
			[
				new Claim(ClaimTypes.Name, session.UserName),
				new Claim(ClaimTypes.Role, session.UserRole.ToString())
			],
			Scheme));
	}
}
