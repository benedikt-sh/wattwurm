using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using RazorSlices;

namespace Wattwurm.Web;

/// <summary>
///		Adds the web interface to the app.
/// </summary>
public static class WebSetup
{
	/// <summary>
	///		Maps the static files and pages.
	/// </summary>
	public static void MapWeb(this WebApplication app)
	{
		app.UseStaticFiles(WebAssets.CreateStaticFileOptions());
		app.MapGet("/", () => Results.RazorSlice<Slices.Devices>());
	}
}
