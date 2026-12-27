using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Wattwurm.Core;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Persistence;
using Wattwurm.Core.Persistence.Migrations;
using Wattwurm.Web;

namespace Wattwurm.Server;

public class Program
{
	public static async Task<int> Main(string[] arguments)
	{
		try
		{
			AppConfig config = ConfigFile.Read(GetConfigPath(arguments));
			await RunServerAsync(arguments, config);

			return 0;
		}
		catch (Exception exception) when (exception is ConfigException or DatabaseException)
		{
			await Console.Error.WriteLineAsync(exception.Message);

			return 1;
		}
	}

	private static string GetConfigPath(string[] arguments)
	{
		IConfiguration options = new ConfigurationBuilder().AddCommandLine(arguments).Build();

		return options["config"] ?? "config.yml";
	}

	private static async Task RunServerAsync(string[] arguments, AppConfig config)
	{
		WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(arguments);
		builder.WebHost.ConfigureKestrel(options => options.Listen(config.ListenAddress));
		builder.Services.AddCore(config);
		builder.Services.AddHealthChecks();

		await using WebApplication app = builder.Build();
		app.MapHealthChecks("/health");
		app.MapWeb();

		foreach (string migration in await app.Services.GetRequiredService<Migrator>().RunAsync())
		{
			app.Logger.LogInformation("Applied migration {Migration}", migration);
		}

		await app.RunAsync();
	}
}
