using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Persistence;
using Wattwurm.Core.Persistence.Migrations;

namespace Wattwurm.Core;

public static class CoreSetup
{
	public static void AddCore(this IServiceCollection services, AppConfig config)
	{
		services.AddSingleton(_ => PostgresConnection.CreateDataSource(config.Database));
		services.AddSingleton(provider => new Migrator(
			provider.GetRequiredService<NpgsqlDataSource>(),
			Migration.ReadEmbedded()));
	}
}
