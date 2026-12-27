using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wattwurm.Core.Configuration;
using Wattwurm.Web;

namespace Wattwurm.Server;

public class Program
{
	public static int Main(string[] arguments)
	{
		try
		{
			AppConfig config = ConfigFile.Read(GetConfigPath(arguments));
			RunServer(arguments, config);

			return 0;
		}
		catch (ConfigException exception)
		{
			Console.Error.WriteLine(exception.Message);

			return 1;
		}
	}

	private static string GetConfigPath(string[] arguments)
	{
		IConfiguration options = new ConfigurationBuilder().AddCommandLine(arguments).Build();

		return options["config"] ?? "config.yml";
	}

	private static void RunServer(string[] arguments, AppConfig config)
	{
		WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(arguments);
		builder.WebHost.ConfigureKestrel(options => options.Listen(config.ListenAddress));
		builder.Services.AddHealthChecks();

		WebApplication app = builder.Build();
		app.MapHealthChecks("/health");
		app.MapWeb();
		app.Run();
	}
}
