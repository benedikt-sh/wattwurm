using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Npgsql;
using Wattwurm.Core.Configuration;
using Wattwurm.Core.Persistence;
using Wattwurm.Server;
using Xunit;

namespace Wattwurm.Tests;

public class ProgramTests(PostgresFixture postgres)
{
	[Fact]
	public async Task Main_MissingConfig_ReturnsError()
	{
		string path = Path.Combine(Path.GetTempPath(), "missing", "config.yml");

		int exitCode = await Program.Main(["--config", path]);

		Assert.Equal(1, exitCode);
	}

	[Fact]
	public async Task Main_UnreachableDatabase_ReturnsError()
	{
		using TestConfig config = new(TestConfig.Content.Replace("port: 5432", "port: 1"));

		int exitCode = await Program.Main(["--config", config.Path]);

		Assert.Equal(1, exitCode);
	}

	[Theory]
	[InlineData("--config missing.yml")]
	[InlineData("--config=missing.yml")]
	[InlineData("--config missing.yml --environment Staging")]
	[InlineData("create-admin --config missing.yml")]
	[InlineData("--config missing.yml create-admin")]
	public async Task Main_ConfigOption_IsUsed(string arguments)
	{
		string error = await ReadErrorAsync(arguments.Split(' '));

		Assert.Contains("missing.yml: cannot be read.", error);
	}

	[Theory]
	[InlineData("create-user", "'create-user'")]
	[InlineData("create-admin anna", "'anna'")]
	[InlineData("--confg other.yml", "'--confg'")]
	[InlineData("create-admin --config", "'--config'")]
	[InlineData("--config=", "'--config'")]
	public async Task Main_InvalidArguments_NamesTheProblem(string arguments, string problem)
	{
		string error = await ReadErrorAsync(arguments.Split(' '));

		Assert.Contains(problem, error);
	}

	[Fact]
	public async Task Main_AddressInUse_ReportsAddress()
	{
		using TcpListener listener = new(IPAddress.Loopback, 0);
		listener.Start();
		using TestConfig config = new(TestConfig.Content.Replace("127.0.0.1:5000", $"{listener.LocalEndpoint}"));

		string error = await ReadErrorAsync("--config", config.Path);

		Assert.Contains($"Cannot listen on listen_address {listener.LocalEndpoint}.", error);
	}

	[Fact]
	public async Task Main_MissingPermission_ReportsDatabaseError()
	{
		DatabaseConfig               database   = postgres.CreateDatabase();
		string                       user       = $"user_{Guid.NewGuid():N}";
		await using NpgsqlDataSource dataSource = PostgresConnection.CreateDataSource(database);
		await using NpgsqlCommand    command    = dataSource.CreateCommand($"CREATE USER {user} PASSWORD 'secret'");
		await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
		using TestConfig config = new(TestConfig.CreateContent(new DatabaseConfig
		{
			Host     = database.Host,
			Port     = database.Port,
			Name     = database.Name,
			User     = user,
			Password = "secret"
		}));

		string error = await ReadErrorAsync("--config", config.Path);

		Assert.Contains("Database error. 42501: permission denied", error);
	}

	[Fact]
	public async Task Main_UnexpectedException_ReportsStackTrace()
	{
		string error = await ReadErrorAsync(null!);

		Assert.Contains("Unexpected error.", error);
		Assert.Contains($"at {typeof(Program).FullName}.{nameof(Program.Main)}", error);
	}

	// Also contains the output of tests that run at the same time.
	private static async Task<string> ReadErrorAsync(params string[] arguments)
	{
		TextWriter         originalError = Console.Error;
		using StringWriter error         = new();
		Console.SetError(error);
		try
		{
			Assert.Equal(1, await Program.Main(arguments));
		}
		finally
		{
			Console.SetError(originalError);
		}

		return error.ToString();
	}
}
