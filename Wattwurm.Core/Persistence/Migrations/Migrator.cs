using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Npgsql;

namespace Wattwurm.Core.Persistence.Migrations;

public class Migrator(NpgsqlDataSource dataSource, IReadOnlyList<Migration> migrations)
{
	// Any constant works, it only has to be the same for all instances of the app.
	private const long LockId = 7_239_550_163;

	private const int NoTimeout = 0;

	// Runs all new migrations in one transaction, so a failure leaves the database as it was before the start.
	public async Task<IReadOnlyList<string>> RunAsync()
	{
		await using NpgsqlConnection  connection   = await OpenConnectionAsync();
		await using NpgsqlTransaction transaction  = await connection.BeginTransactionAsync();
		HashSet<string>               appliedNames = await LockAndReadAppliedAsync(connection);
		List<Migration> newMigrations = migrations
			.Where(migration => !appliedNames.Contains(migration.Name))
			.OrderBy(migration => migration.Name, StringComparer.Ordinal)
			.ToList();

		foreach (Migration migration in newMigrations)
		{
			await ApplyAsync(connection, migration);
		}

		await transaction.CommitAsync();

		return newMigrations.Select(migration => migration.Name).ToList();
	}

	private async Task<NpgsqlConnection> OpenConnectionAsync()
	{
		try
		{
			return await dataSource.OpenConnectionAsync();
		}
		catch (NpgsqlException exception)
		{
			throw new DatabaseException($"Cannot connect to Postgres. {exception.Message}", exception);
		}
	}

	private static async Task<HashSet<string>> LockAndReadAppliedAsync(NpgsqlConnection connection)
	{
		await connection.ExecuteAsync(
			"""
			SELECT pg_advisory_xact_lock(@LockId);

			CREATE TABLE IF NOT EXISTS schema_migrations (
				"Name" text PRIMARY KEY,
				"AppliedAt" timestamptz NOT NULL DEFAULT now()
			);
			""",
			new
			{
				LockId
			},
			commandTimeout: NoTimeout);

		return (await connection.QueryAsync<string>("""SELECT "Name" FROM schema_migrations""")).ToHashSet();
	}

	private static async Task ApplyAsync(NpgsqlConnection connection, Migration migration)
	{
		try
		{
			await connection.ExecuteAsync(migration.Sql, commandTimeout: NoTimeout);
			await connection.ExecuteAsync(
				"""INSERT INTO schema_migrations ("Name") VALUES (@Name)""",
				new
				{
					migration.Name
				});
		}
		catch (NpgsqlException exception)
		{
			throw new DatabaseException($"Migration {migration.Name} failed. {exception.Message}", exception);
		}
	}
}
