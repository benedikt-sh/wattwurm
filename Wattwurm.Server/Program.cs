using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Wattwurm.Core;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Devices;
using Wattwurm.Core.Persistence;
using Wattwurm.Core.Persistence.Migrations;
using Wattwurm.Server.Commands;
using Wattwurm.Web;

namespace Wattwurm.Server;

public class Program
{
	public static async Task<int> Main(string[] arguments)
	{
		try
		{
			CommandLine commandLine = CommandLine.Parse(arguments);
			AppConfig   config      = ConfigFile.Read(commandLine.ConfigPath);
			if (commandLine.Command == CreateAdminCommand.Name)
			{
				return await CreateAdminAsync(config);
			}

			await RunServerAsync(arguments, config);

			return 0;
		}
		catch (Exception exception) when (exception is CommandLineException or ConfigException or DatabaseException)
		{
			await Console.Error.WriteLineAsync(exception.Message);

			return 1;
		}
	}

	private static async Task<int> CreateAdminAsync(AppConfig config)
	{
		ServiceCollection services = new();
		services.AddCore(config);
		services.AddSingleton<IPrompt, ConsolePrompt>();
		services.AddScoped<CreateAdminCommand>();

		await using ServiceProvider provider = services.BuildServiceProvider();
		await provider.GetRequiredService<Migrator>().RunAsync();
		await using AsyncServiceScope scope = provider.CreateAsyncScope();

		return await scope.ServiceProvider.GetRequiredService<CreateAdminCommand>().RunAsync();
	}

	private static async Task RunServerAsync(string[] arguments, AppConfig config)
	{
		WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(arguments);
		builder.WebHost.ConfigureKestrel(options => options.Listen(config.ListenAddress));
		builder.Services.AddCore(config);
		builder.Services.AddHealthChecks();
		builder.Services.AddWeb();

		await using WebApplication app = builder.Build();
		app.MapHealthChecks("/health").AllowAnonymous();
		app.MapWeb();

		foreach (string migration in await app.Services.GetRequiredService<Migrator>().RunAsync())
		{
			app.Logger.LogInformation("Applied migration {Migration}", migration);
		}

		await WarnAboutUnreadablePasswordsAsync(app);
		await app.RunAsync();
	}

	private static async Task WarnAboutUnreadablePasswordsAsync(WebApplication app)
	{
		await using AsyncServiceScope scope = app.Services.CreateAsyncScope();

		DevicePasswordService passwordService = scope.ServiceProvider.GetRequiredService<DevicePasswordService>();

		Dictionary<string, string?> passwords           = await passwordService.ReadAllAsync();
		int                         unreadablePasswords = passwords.Values.Count(password => password is null);
		if (unreadablePasswords > 0)
		{
			app.Logger.LogWarning(
				"{Count} stored device passwords are unreadable, encryption_key is not the key they were stored with",
				unreadablePasswords);
		}
	}
}
