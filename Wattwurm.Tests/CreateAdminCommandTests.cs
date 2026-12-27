using System.Collections.Generic;
using System.Threading.Tasks;
using Wattwurm.Core.Users;
using Wattwurm.Server.Commands;
using Xunit;

namespace Wattwurm.Tests;

public sealed class CreateAdminCommandTests(PostgresFixture postgres)
	: IAsyncLifetime
{
	private const string Password = "correct horse battery";

	private TestDatabase _database = null!;

	public async ValueTask InitializeAsync()
	{
		_database = await TestDatabase.CreateAsync(postgres);
	}

	[Fact]
	public async Task RunAsync_ValidAnswers_CreatesAdmin()
	{
		int exitCode = await RunAsync("anna", Password, Password);

		Assert.Equal(0, exitCode);
		Assert.Equal(1L, await CountAdminsAsync());
	}

	[Fact]
	public async Task RunAsync_TakenName_ReturnsError()
	{
		await RunAsync("anna", Password, Password);

		int exitCode = await RunAsync("Anna", Password, Password);

		Assert.Equal(1, exitCode);
		Assert.Equal(1L, await CountAdminsAsync());
	}

	[Theory]
	[InlineData("", Password, Password)]
	[InlineData("anna", "short", "short")]
	[InlineData("anna", Password, "something else")]
	public async Task RunAsync_InvalidAnswers_CreatesNothing(string name, string password, string repeatedPassword)
	{
		int exitCode = await RunAsync(name, password, repeatedPassword);

		Assert.Equal(1, exitCode);
		Assert.Equal(0L, await CountAdminsAsync());
	}

	public async ValueTask DisposeAsync()
	{
		await _database.DisposeAsync();
	}

	private Task<int> RunAsync(params string[] answers)
	{
		return new CreateAdminCommand(_database.Get<UserService>(), new TestPrompt(answers)).RunAsync();
	}

	private Task<object?> CountAdminsAsync()
	{
		return _database.ExecuteAsync("SELECT count(*) FROM users WHERE \"Role\" = 'admin'");
	}

	private class TestPrompt(string[] answers)
		: IPrompt
	{
		private readonly Queue<string> _answers = new(answers);

		public string AskText(string label)
		{
			return _answers.Dequeue();
		}

		public string AskSecret(string label)
		{
			return _answers.Dequeue();
		}
	}
}
