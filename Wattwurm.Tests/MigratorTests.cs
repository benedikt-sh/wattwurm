using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Persistence;
using Wattwurm.Core.Persistence.Migrations;
using Xunit;

namespace Wattwurm.Tests;

public sealed class MigratorTests(PostgresFixture postgres)
	: IAsyncDisposable
{
	private static readonly Migration CreateTable = new("0001_create.sql", "CREATE TABLE entries (\"Value\" text)");

	private static readonly Migration InsertFirst = new("0002_first.sql", "INSERT INTO entries VALUES ('first')");

	private static readonly Migration InsertSecond = new("0010_second.sql", "INSERT INTO entries VALUES ('second')");

	private static readonly Migration Failing = new("0011_failing.sql", "CREATE TABLE other (); SELECT missing");

	private readonly NpgsqlDataSource _dataSource = PostgresConnection.CreateDataSource(postgres.CreateDatabase());

	private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

	[Fact]
	public async Task RunAsync_RunsMigrationsInOrder()
	{
		IReadOnlyList<string> applied = await RunAsync(InsertSecond, CreateTable, InsertFirst);

		Assert.Equal([CreateTable.Name, InsertFirst.Name, InsertSecond.Name], applied);
		Assert.Equal(["first", "second"], await ReadEntriesAsync());
	}

	[Fact]
	public async Task RunAsync_RunsEveryMigrationOnce()
	{
		await RunAsync(CreateTable, InsertFirst);

		Assert.Empty(await RunAsync(CreateTable, InsertFirst));
		Assert.Equal([InsertSecond.Name], await RunAsync(CreateTable, InsertFirst, InsertSecond));
		Assert.Equal(["first", "second"], await ReadEntriesAsync());
	}

	[Fact]
	public async Task RunAsync_StartedTwiceAtTheSameTime_RunsEveryMigrationOnce()
	{
		await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RunAsync(CreateTable, InsertFirst)));

		Assert.Equal(["first"], await ReadEntriesAsync());
	}

	[Fact]
	public async Task RunAsync_FailingMigration_LeavesDatabaseUnchanged()
	{
		DatabaseException exception = await Assert.ThrowsAsync<DatabaseException>(
			() => RunAsync(CreateTable, InsertFirst, Failing));

		Assert.StartsWith($"Migration {Failing.Name} failed.", exception.Message);
		Assert.Empty(await ReadTablesAsync());
	}

	[Fact]
	public async Task RunAsync_FailingUpdate_KeepsPreviousState()
	{
		await RunAsync(CreateTable, InsertFirst);

		await Assert.ThrowsAsync<DatabaseException>(() => RunAsync(CreateTable, InsertFirst, InsertSecond, Failing));

		Assert.Equal(["entries", "schema_migrations"], await ReadTablesAsync());
		Assert.Equal(["first"], await ReadEntriesAsync());
	}

	[Fact]
	public async Task RunAsync_WrongPassword_ReportsConnectionError()
	{
		DatabaseConfig database = postgres.CreateDatabase();
		await using NpgsqlDataSource dataSource = PostgresConnection.CreateDataSource(new DatabaseConfig
		{
			Host     = database.Host,
			Port     = database.Port,
			Name     = database.Name,
			User     = database.User,
			Password = "wrong"
		});

		DatabaseException exception = await Assert.ThrowsAsync<DatabaseException>(
			() => new Migrator(dataSource, []).RunAsync());

		Assert.StartsWith("Cannot connect to Postgres.", exception.Message);
	}

	public async ValueTask DisposeAsync()
	{
		await _dataSource.DisposeAsync();
	}

	private Task<IReadOnlyList<string>> RunAsync(params Migration[] migrations)
	{
		return new Migrator(_dataSource, migrations).RunAsync();
	}

	private Task<List<string>> ReadEntriesAsync()
	{
		return ReadAsync("SELECT \"Value\" FROM entries");
	}

	private Task<List<string>> ReadTablesAsync()
	{
		return ReadAsync("SELECT tablename::text FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename");
	}

	private async Task<List<string>> ReadAsync(string sql)
	{
		await using NpgsqlCommand    command = _dataSource.CreateCommand(sql);
		await using NpgsqlDataReader reader  = await command.ExecuteReaderAsync(CancellationToken);
		List<string>                 values  = [];
		while (await reader.ReadAsync(CancellationToken))
		{
			values.Add(reader.GetString(0));
		}

		return values;
	}
}
