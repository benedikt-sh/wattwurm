using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Devices;
using Wattwurm.Core.Persistence;
using Wattwurm.Core.Persistence.Commands;
using Wattwurm.Core.Persistence.Migrations;
using Wattwurm.Core.Persistence.Queries;
using Wattwurm.Core.Users;

namespace Wattwurm.Core;

public static class CoreSetup
{
	// Recommended by OWASP for PBKDF2-HMAC-SHA512, the default is 100,000.
	private const int PasswordHashIterations = 220_000;

	public static void AddCore(this IServiceCollection services, AppConfig config)
	{
		services.AddSingleton(config);
		services.AddSingleton(_ => PostgresConnection.CreateDataSource(config.Database));
		services.AddSingleton(provider => new Migrator(
			provider.GetRequiredService<NpgsqlDataSource>(),
			Migration.ReadEmbedded()));

		// Dapper opens the connection for each statement, so it only leaves the pool while it is used.
		services.AddScoped<IDbConnection>(provider =>
			provider.GetRequiredService<NpgsqlDataSource>().CreateConnection());
		services.AddScoped<IUserQueries, UserQueries>();
		services.AddScoped<IUserCommands, UserCommands>();
		services.AddScoped<ISessionQueries, SessionQueries>();
		services.AddScoped<ISessionCommands, SessionCommands>();

		services.Configure<PasswordHasherOptions>(options => options.IterationCount = PasswordHashIterations);
		services.AddSingleton<IPasswordHasher<string>, PasswordHasher<string>>();
		services.AddScoped<IDeviceQueries, DeviceQueries>();
		services.AddScoped<IDeviceCommands, DeviceCommands>();
		services.AddSingleton(new DevicePasswordCipher(config.EncryptionKey));
		services.AddScoped<DevicePasswordService>();
		services.AddSingleton<DevicePasswordChecker>();
		services.AddScoped<DeviceService>();
		services.AddScoped<UserService>();
		services.AddScoped<SessionService>();
	}
}
