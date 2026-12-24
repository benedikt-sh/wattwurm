using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Wattwurm.Web;

namespace Wattwurm.Server;

public class Program
{
	public static void Main(string[] arguments)
	{
		WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(arguments);
		builder.Services.AddHealthChecks();

		WebApplication app = builder.Build();
		app.MapHealthChecks("/health");
		app.MapWeb();
		app.Run();
	}
}
