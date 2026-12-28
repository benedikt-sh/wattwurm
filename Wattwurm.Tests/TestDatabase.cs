using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Wattwurm.Core;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Persistence.Migrations;

namespace Wattwurm.Tests;

// A migrated database with the services that use it.
public sealed class TestDatabase
	: IAsyncDisposable
{
	private readonly ServiceProvider _provider;

	private readonly AsyncServiceScope _scope;

	private TestDatabase(ServiceProvider provider)
	{
		_provider = provider;
		_scope    = provider.CreateAsyncScope();
	}

	public static async Task<TestDatabase> CreateAsync(PostgresFixture postgres)
	{
		using TestConfig  config   = new(TestConfig.CreateContent(postgres.CreateDatabase()));
		ServiceCollection services = new();
		services.AddCore(ConfigFile.Read(config.Path));
		ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);
		await provider.GetRequiredService<Migrator>().RunAsync();

		return new TestDatabase(provider);
	}

	public T Get<T>()
		where T : notnull
	{
		return _scope.ServiceProvider.GetRequiredService<T>();
	}

	public async Task<object?> ExecuteAsync(string sql)
	{
		await using NpgsqlCommand command = Get<NpgsqlDataSource>().CreateCommand(sql);

		return await command.ExecuteScalarAsync();
	}

	public async ValueTask DisposeAsync()
	{
		await _scope.DisposeAsync();
		await _provider.DisposeAsync();
	}
}
