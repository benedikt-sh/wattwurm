using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using RazorSlices;
using Wattwurm.Web.Authentication;

namespace Wattwurm.Web;

/// <summary>
///		Adds the web interface to the app.
/// </summary>
public static class WebSetup
{
	public static void AddWeb(this IServiceCollection services)
	{
		services.AddAuthenticationCore(options =>
		{
			options.DefaultScheme = SessionAuthenticationHandler.Scheme;
			options.AddScheme<SessionAuthenticationHandler>(SessionAuthenticationHandler.Scheme, displayName: null);
		});
		services.AddAuthorization(options =>
		{
			options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
		});
	}

	/// <summary>
	///		Maps the static files and pages.
	/// </summary>
	public static void MapWeb(this WebApplication app)
	{
		// Everything after the static files needs a session, unless the endpoint allows anonymous access.
		app.UseStaticFiles(WebAssets.CreateStaticFileOptions());
		app.Use(RejectCrossOriginRequestsAsync);
		app.UseAuthentication();
		app.UseAuthorization();

		app.MapSignIn();
		app.MapGet("/", () => Results.RazorSlice<Slices.Devices>());
	}

	// ASP.NET Core only checks endpoints with form parameters on its own.
	private static async Task RejectCrossOriginRequestsAsync(HttpContext context, RequestDelegate next)
	{
		ICsrfProtection      protection = context.RequestServices.GetRequiredService<ICsrfProtection>();
		CsrfProtectionResult result     = await protection.ValidateAsync(context);
		if (!result.IsAllowed)
		{
			context.Response.StatusCode = StatusCodes.Status403Forbidden;

			return;
		}

		await next(context);
	}
}
