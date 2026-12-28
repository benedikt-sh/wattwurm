using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Npgsql;

namespace Wattwurm.Core.Persistence.Migrations;

/// <summary>
///		Brings the database schema up to date.
/// </summary>
public class Migrator(NpgsqlDataSource dataSource, IReadOnlyList<Migration> migrations)
{
	/// <summary>
	///		Turns off the timeout, because a migration can take long.
	/// </summary>
	private const int NoTimeout = 0;

	/// <summary>
	///		Runs all new migrations in one transaction, so a failure leaves the database as it was before the start.
	/// </summary>
	/// <returns>The names of the migrations that were run.</returns>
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

	/// <summary>
	///		Opens a connection and reports failures as <see cref="DatabaseException"/>.
	/// </summary>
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

	/// <summary>
	///		Waits until no other instance migrates, then reads the names of the migrations that have already been run.
	/// </summary>
	private static async Task<HashSet<string>> LockAndReadAppliedAsync(NpgsqlConnection connection)
	{
		await connection.ExecuteAsync(
			"""
			SELECT pg_advisory_xact_lock(hashtext('wattwurm_migrations'));

			CREATE TABLE IF NOT EXISTS schema_migrations (
				"Name" text PRIMARY KEY,
				"AppliedAt" timestamptz NOT NULL DEFAULT now()
			);
			""",
			commandTimeout: NoTimeout);

		return (await connection.QueryAsync<string>("""SELECT "Name" FROM schema_migrations""")).ToHashSet();
	}

	/// <summary>
	///		Runs a migration and stores its name.
	/// </summary>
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
