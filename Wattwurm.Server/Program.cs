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

/// <summary>
///		The entry point of the app.
/// </summary>
public class Program
{
	/// <summary>
	///		Runs the command line and reports all errors.
	/// </summary>
	/// <returns>The exit code, 0 for success.</returns>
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
			RootCommand rootCommand = RootCommandFactory.Create(config => RunServerAsync(arguments, config));

			return await rootCommand.Parse(arguments).InvokeAsync(invocation);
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

	/// <summary>
	///		Opens the socket for the web interface.
	///		Kestrel would open it itself, but then the host logs a stack trace when the address is in use.
	/// </summary>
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

	/// <summary>
	///		Applies new migrations and runs the web server until the app is stopped.
	/// </summary>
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

	/// <summary>
	///		Logs a warning if the encryption key does not match the stored device passwords.
	/// </summary>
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
