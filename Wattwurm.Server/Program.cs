using System;
using System.Collections.Generic;
using System.CommandLine;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Transport.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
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
	// Read by ASP.NET Core
	private static readonly string[] HostOptions = ["--environment", "--contentRoot", "--applicationName"];

	public static async Task<int> Main(string[] arguments)
	{
		// Exceptions are reported below, and ASP.NET Core shuts down on its own.
		InvocationConfiguration invocation = new()
		{
			EnableDefaultExceptionHandler = false,
			ProcessTerminationTimeout     = null
		};
		try
		{
			return await CreateRootCommand(arguments).Parse(arguments).InvokeAsync(invocation);
		}
		catch (Exception exception) when (exception is ConfigException or DatabaseException)
		{
			await Console.Error.WriteLineAsync(exception.Message);

			return 1;
		}
		catch (NpgsqlException exception)
		{
			await Console.Error.WriteLineAsync($"Database error. {exception.Message}");

			return 1;
		}
		catch (Exception exception)
		{
			await Console.Error.WriteLineAsync($"Unexpected error. {exception}");

			return 1;
		}
	}

	private static RootCommand CreateRootCommand(string[] arguments)
	{
		Option<string> configOption = new("--config")
		{
			Description         = "Path of the config file",
			DefaultValueFactory = _ => "config.yml",
			Recursive           = true
		};

		Command createAdmin = new("create-admin", "Create an admin");
		createAdmin.SetAction((result, _) => CreateAdminAsync(ConfigFile.Read(result.GetRequiredValue(configOption))));

		RootCommand root = new("Start the server")
		{
			configOption,
			createAdmin
		};
		foreach (string name in HostOptions)
		{
			root.Add(new Option<string>(name)
			{
				Hidden = true
			});
		}

		root.SetAction((result, _) =>
			RunServerAsync(arguments, ConfigFile.Read(result.GetRequiredValue(configOption))));

		return root;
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

	// Kestrel would open the socket itself, but then the host logs a stack trace when the address is in use.
	private static Socket OpenSocket(IPEndPoint address)
	{
		try
		{
			return SocketTransportOptions.CreateDefaultBoundListenSocket(address);
		}
		catch (SocketException exception)
		{
			throw new ConfigException($"Cannot listen on listen_address {address}. {exception.Message}", exception);
		}
	}

	private static async Task RunServerAsync(string[] arguments, AppConfig config)
	{
		using Socket socket = OpenSocket(config.ListenAddress);

		WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(arguments);
		builder.WebHost.ConfigureKestrel(options => options.Listen(config.ListenAddress));
		builder.Services.Configure<SocketTransportOptions>(options => options.CreateBoundListenSocket = _ => socket);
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
