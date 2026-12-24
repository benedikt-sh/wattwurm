using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using RazorSlices;

namespace Wattwurm.Web;

public static class WebSetup
{
	public static void MapWeb(this WebApplication app)
	{
		app.UseStaticFiles(WebAssets.CreateStaticFileOptions());
		app.MapGet("/", () => Results.RazorSlice<Slices.Devices>());
	}
}
