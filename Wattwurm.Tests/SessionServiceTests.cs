using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Wattwurm.Core.Users;
using Xunit;

namespace Wattwurm.Tests;

public sealed class SessionServiceTests(PostgresFixture postgres)
	: IAsyncLifetime
{
	private const string Password = "correct horse battery";

	private TestDatabase _database = null!;

	private int _userId;

	private SessionService Sessions => _database.Get<SessionService>();

	public async ValueTask InitializeAsync()
	{
		_database = await TestDatabase.CreateAsync(postgres);
		var users = _database.Get<UserService>();
		await users.CreateAsync("anna", Password, UserRole.Operator);
		_userId = (await users.CheckPasswordAsync("anna", Password))!.Value;
	}

	[Fact]
	public async Task FindAsync_ReturnsUserOnlyForTheToken()
	{
		string token = await Sessions.CreateAsync(_userId);

		Assert.Equal(new Session("anna", UserRole.Operator, IsExtended: false), await Sessions.FindAsync(token));
		Assert.Null(await Sessions.FindAsync($"{token}x"));
	}

	[Theory]
	[InlineData("DELETE FROM sessions")]
	[InlineData("DELETE FROM users")]
	[InlineData("UPDATE sessions SET \"ExpiresAt\" = now()")]
	public async Task FindAsync_DeletedOrExpiredSession_ReturnsNull(string sql)
	{
		string token = await Sessions.CreateAsync(_userId);
		await _database.ExecuteAsync(sql);

		Assert.Null(await Sessions.FindAsync(token));
	}

	[Fact]
	public async Task FindAsync_ExtendsSessionOnceADay()
	{
		string token = await Sessions.CreateAsync(_userId);
		await _database.ExecuteAsync("UPDATE sessions SET \"ExpiresAt\" = now() + interval '1 minute'");

		Session? first  = await Sessions.FindAsync(token);
		Session? second = await Sessions.FindAsync(token);

		Assert.True(first?.IsExtended);
		Assert.False(second?.IsExtended);
		Assert.Equal(
			true,
			await _database.ExecuteAsync("SELECT \"ExpiresAt\" > now() + interval '29 days' FROM sessions"));
	}

	[Fact]
	public async Task DeleteAsync_DeletesOnlyThisSession()
	{
		string deletedToken = await Sessions.CreateAsync(_userId);
		string otherToken   = await Sessions.CreateAsync(_userId);

		await Sessions.DeleteAsync(deletedToken);

		Assert.Null(await Sessions.FindAsync(deletedToken));
		Assert.NotNull(await Sessions.FindAsync(otherToken));
	}

	[Fact]
	public async Task CreateAsync_DeletesExpiredSessions()
	{
		await Sessions.CreateAsync(_userId);
		await _database.ExecuteAsync("UPDATE sessions SET \"ExpiresAt\" = now()");

		await Sessions.CreateAsync(_userId);

		Assert.Equal(1L, await _database.ExecuteAsync("SELECT count(*) FROM sessions"));
	}

	[Fact]
	public async Task CreateAsync_TooManySessions_EndsTheLeastRecentlyUsed()
	{
		var users = _database.Get<UserService>();
		await users.CreateAsync("berta", Password, UserRole.Viewer);
		string otherUser = await Sessions.CreateAsync((await users.CheckPasswordAsync("berta", Password))!.Value);
		string first     = await Sessions.CreateAsync(_userId);
		string second    = await Sessions.CreateAsync(_userId);
		await _database.ExecuteAsync("UPDATE sessions SET \"ExpiresAt\" = \"ExpiresAt\" - interval '2 days'");
		await Sessions.FindAsync(first);

		await Sessions.CreateAsync(_userId);
		await Sessions.CreateAsync(_userId);
		string fifth = await Sessions.CreateAsync(_userId);

		Assert.Null(await Sessions.FindAsync(second));
		Assert.NotNull(await Sessions.FindAsync(first));
		Assert.NotNull(await Sessions.FindAsync(fifth));
		Assert.NotNull(await Sessions.FindAsync(otherUser));
	}

	[Fact]
	public async Task CreateAsync_StoresOnlyTheHashOfTheToken()
	{
		string token = await Sessions.CreateAsync(_userId);

		byte[] tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
		Assert.Equal(tokenHash, await _database.ExecuteAsync("SELECT \"TokenHash\" FROM sessions"));
	}

	public async ValueTask DisposeAsync()
	{
		await _database.DisposeAsync();
	}
}
