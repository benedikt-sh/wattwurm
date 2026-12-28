using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Wattwurm.Core.Users;

namespace Wattwurm.Web.Authentication;

// Does not use the base class of ASP.NET Core, because its setup also starts the data protection with keys on disk.
internal class SessionAuthenticationHandler(SessionService sessions)
	: IAuthenticationHandler
{
	public const string Scheme = "Session";

	private HttpContext _context = null!;

	private Task<AuthenticateResult>? _result;

	public Task InitializeAsync(AuthenticationScheme scheme, HttpContext context)
	{
		_context = context;

		return Task.CompletedTask;
	}

	public Task<AuthenticateResult> AuthenticateAsync()
	{
		return _result ??= ReadSessionAsync();
	}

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

	public Task ForbidAsync(AuthenticationProperties? properties)
	{
		_context.Response.StatusCode = StatusCodes.Status403Forbidden;

		return Task.CompletedTask;
	}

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
