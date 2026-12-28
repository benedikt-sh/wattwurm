using System;
using System.Threading.Tasks;
using Npgsql;
using Testcontainers.PostgreSql;
using Wattwurm.Core.Configuration;
using Wattwurm.Tests;
using Xunit;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace Wattwurm.Tests;

public class PostgresFixture
	: IAsyncLifetime
{
	private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

	public async ValueTask InitializeAsync()
	{
		await _container.StartAsync();
	}

	// Every caller gets its own empty database, so that the tests can run in parallel.
	public DatabaseConfig CreateDatabase()
	{
		string                        name       = $"test_{Guid.NewGuid():N}";
		NpgsqlConnectionStringBuilder server     = new(_container.GetConnectionString());
		using NpgsqlConnection        connection = new(server.ConnectionString);
		connection.Open();
		using NpgsqlCommand command = new($"CREATE DATABASE {name}", connection);
		command.ExecuteNonQuery();

		return new DatabaseConfig
		{
			Host     = server.Host!,
			Port     = server.Port,
			Name     = name,
			User     = server.Username!,
			Password = server.Password!
		};
	}

	public async ValueTask DisposeAsync()
	{
		await _container.DisposeAsync();
		GC.SuppressFinalize(this);
	}
}
