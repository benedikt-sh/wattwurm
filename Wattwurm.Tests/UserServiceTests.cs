using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Wattwurm.Core.Users;
using Xunit;

namespace Wattwurm.Tests;

public sealed class UserServiceTests(PostgresFixture postgres)
	: IAsyncLifetime
{
	private const string Password = "correct horse battery";

	private TestDatabase _database = null!;

	private UserService Users => _database.Get<UserService>();

	public async ValueTask InitializeAsync()
	{
		_database = await TestDatabase.CreateAsync(postgres);
	}

	[Theory]
	[InlineData(UserRole.Viewer, "viewer")]
	[InlineData(UserRole.Operator, "operator")]
	[InlineData(UserRole.Admin, "admin")]
	public async Task CreateAsync_StoresTrimmedNameAndRole(UserRole role, string storedRole)
	{
		CreateUserResult result = await Users.CreateAsync(" Anna ", Password, role);

		Assert.Equal(CreateUserResult.Created, result);
		Assert.Equal("Anna", await _database.ExecuteAsync("SELECT \"Name\" FROM users"));
		Assert.Equal(storedRole, await _database.ExecuteAsync("SELECT \"Role\" FROM users"));
	}

	[Fact]
	public async Task CreateAsync_StoresPasswordAsHash()
	{
		await Users.CreateAsync("anna", Password, UserRole.Admin);

		string hash   = Assert.IsType<string>(await _database.ExecuteAsync("SELECT \"PasswordHash\" FROM users"));
		var    hasher = _database.Get<IPasswordHasher<string>>();
		Assert.DoesNotContain(Password, hash);
		Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword("anna", hash, Password));
		Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword("anna", hash, "wrong"));
	}

	[Theory]
	[InlineData("anna")]
	[InlineData("Anna")]
	[InlineData(" anna ")]
	public async Task CreateAsync_TakenName_IsRejected(string name)
	{
		await Users.CreateAsync("anna", Password, UserRole.Admin);

		Assert.Equal(CreateUserResult.NameTaken, await Users.CreateAsync(name, Password, UserRole.Admin));
	}

	[Theory]
	[InlineData("", Password, CreateUserResult.NameMissing)]
	[InlineData("  ", Password, CreateUserResult.NameMissing)]
	[InlineData("anna", "", CreateUserResult.PasswordTooShort)]
	[InlineData("anna", "11 signs...", CreateUserResult.PasswordTooShort)]
	[InlineData("anna", "12 signs....", CreateUserResult.Created)]
	public async Task CreateAsync_ChecksNameAndPassword(string name, string password, CreateUserResult expected)
	{
		Assert.Equal(expected, await Users.CreateAsync(name, password, UserRole.Admin));
	}

	[Fact]
	public async Task CheckPasswordAsync_ReturnsIdOnlyForTheRightPassword()
	{
		await Users.CreateAsync("Anna", Password, UserRole.Viewer);

		object? id = await _database.ExecuteAsync("SELECT \"Id\" FROM users");
		Assert.Equal(id, await Users.CheckPasswordAsync(" anna ", Password));
		Assert.Null(await Users.CheckPasswordAsync("anna", "wrong horse battery"));
		Assert.Null(await Users.CheckPasswordAsync("berta", Password));
	}

	public async ValueTask DisposeAsync()
	{
		await _database.DisposeAsync();
	}
}
