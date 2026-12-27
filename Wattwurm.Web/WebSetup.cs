using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using RazorSlices;
using Wattwurm.Web.Authentication;

namespace Wattwurm.Web;

public static class WebSetup
{
	public static void AddWeb(this IServiceCollection services)
	{
		services.AddAuthenticationCore(options =>
		{
			options.DefaultScheme = SessionAuthenticationHandler.Scheme;
			options.AddScheme<SessionAuthenticationHandler>(SessionAuthenticationHandler.Scheme, displayName: null);
		});
		services.AddAuthorization();
	}

	public static void MapWeb(this WebApplication app)
	{
		app.UseStaticFiles(WebAssets.CreateStaticFileOptions());
		app.UseAuthentication();
		app.UseAuthorization();

		app.MapSignIn();
		app.MapGet("/", () => Results.RazorSlice<Slices.Devices>());
	}
}
