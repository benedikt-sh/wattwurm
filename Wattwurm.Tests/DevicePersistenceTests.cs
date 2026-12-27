using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Wattwurm.Core.Devices;
using Wattwurm.Core.Persistence.Commands;
using Xunit;

namespace Wattwurm.Tests;

public sealed class DevicePersistenceTests(PostgresFixture postgres)
	: IAsyncLifetime
{
	private const string MacAddress = "AABBCCDDEEFF";

	private TestDatabase _database = null!;

	private IDeviceCommands Commands => _database.Get<IDeviceCommands>();

	public async ValueTask InitializeAsync()
	{
		_database = await TestDatabase.CreateAsync(postgres);
	}

	[Fact]
	public async Task SaveDiscoveredAsync_UnknownDevice_IsNew()
	{
		await Commands.SaveDiscoveredAsync(MacAddress, "192.168.1.10", "Plug S Gen3", true);

		Assert.Equal("new 192.168.1.10 Plug S Gen3 true", await ReadDeviceAsync());
	}

	[Theory]
	[InlineData("new")]
	[InlineData("added")]
	[InlineData("ignored")]
	public async Task SaveDiscoveredAsync_KnownDevice_UpdatesAddressAndKeepsStatus(string status)
	{
		await Commands.SaveDiscoveredAsync(MacAddress, "192.168.1.10", "Plug S Gen3", true);
		await _database.ExecuteAsync(
			$"UPDATE devices SET \"Status\" = '{status}', \"Name\" = 'Desk', \"Icon\" = 'plug'");

		await Commands.SaveDiscoveredAsync(MacAddress, "192.168.1.20", "Plug S Gen3", false);

		Assert.Equal($"{status} 192.168.1.20 Plug S Gen3 false", await ReadDeviceAsync());
		Assert.Equal("Desk", await _database.ExecuteAsync("SELECT \"Name\" FROM devices"));
	}

	[Fact]
	public async Task SaveDiscoveredAsync_WithoutIpAddress_IsAccepted()
	{
		await Commands.SaveDiscoveredAsync(MacAddress, null, "BLU TRV", false);

		Assert.Equal(DBNull.Value, await _database.ExecuteAsync("SELECT \"IpAddress\" FROM devices"));
	}

	[Fact]
	public async Task ReadAllPasswords_MarksUnreadableOnes()
	{
		await Commands.SaveDiscoveredAsync(MacAddress, "192.168.1.10", "Plug S Gen3", true);
		await Commands.SaveDiscoveredAsync("AABBCCDDEE01", "192.168.1.11", "Plug S Gen3", true);
		await Commands.SaveDiscoveredAsync("AABBCCDDEE02", "192.168.1.12", "Plug S Gen3", false);
		string value = Convert.ToHexString(_database.Get<DevicePasswordCipher>().Encrypt(MacAddress, "secret"));

		// The second device gets the value of the first one.
		await _database.ExecuteAsync(
			$"UPDATE devices SET \"EncryptedPassword\" = '\\x{value}' WHERE \"NeedsPassword\"");

		Dictionary<string, string?> passwords = await _database.Get<DevicePasswordService>().ReadAllAsync();
		Assert.Equal(2, passwords.Count);
		Assert.Equal("secret", passwords[MacAddress]);
		Assert.Null(passwords["AABBCCDDEE01"]);
	}

	public async ValueTask DisposeAsync()
	{
		await _database.DisposeAsync();
	}

	private Task<object?> ReadDeviceAsync()
	{
		return _database.ExecuteAsync(
			"SELECT concat_ws(' ', \"Status\", \"IpAddress\", \"Model\", \"NeedsPassword\"::text) FROM devices");
	}
}
