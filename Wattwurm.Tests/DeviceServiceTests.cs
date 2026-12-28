using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Wattwurm.Core.Devices;
using Wattwurm.Core.Persistence.Commands;
using Wattwurm.Core.Persistence.Queries;
using Wattwurm.Core.Persistence.ViewModels;
using Xunit;

namespace Wattwurm.Tests;

public sealed class DeviceServiceTests(PostgresFixture postgres)
	: IAsyncLifetime
{
	private const string MacAddress = "AABBCCDDEEFF";

	private const string Password = "pässword";

	private static readonly DeviceDetails Details = new("Prod server", "server", 1);

	private TestDatabase _database = null!;

	private DeviceService Devices => _database.Get<DeviceService>();

	private IDeviceCommands Commands => _database.Get<IDeviceCommands>();

	private IDeviceQueries Queries => _database.Get<IDeviceQueries>();

	public async ValueTask InitializeAsync()
	{
		_database = await TestDatabase.CreateAsync(postgres);
	}

	[Fact]
	public async Task AddAsync_RightPassword_StoresDeviceAndPassword()
	{
		await using FakeShelly shelly = await FakeShelly.StartAsync(MacAddress, Password);
		await Commands.SaveDiscoveredAsync(MacAddress, shelly.Address, "Plug S Gen3", true);

		AddDeviceResult result = await AddAsync(Details with { Name = " Prod server " }, Password);

		Assert.Equal(AddDeviceResult.Added, result);
		Assert.Empty(await Queries.ReadNewAsync());
		DeviceViewModel device = Assert.Single(await Queries.ReadAddedAsync());
		Assert.Equal(("Prod server", "server", 1), (device.Name, device.Icon, device.Number));
		Dictionary<string, string?> passwords = await _database.Get<DevicePasswordService>().ReadAllAsync();
		Assert.Equal(Password, passwords[MacAddress]);
	}

	[Theory]
	[InlineData("wrong", AddDeviceResult.PasswordRejected)]
	[InlineData("", AddDeviceResult.PasswordMissing)]
	[InlineData(null, AddDeviceResult.PasswordMissing)]
	public async Task AddAsync_WrongPassword_StoresNothing(string? password, AddDeviceResult expected)
	{
		await using FakeShelly shelly = await FakeShelly.StartAsync(MacAddress, Password);
		await Commands.SaveDiscoveredAsync(MacAddress, shelly.Address, "Plug S Gen3", true);

		Assert.Equal(expected, await AddAsync(Details, password));
		Assert.Single(await Queries.ReadNewAsync());
		Assert.Empty(await _database.Get<DevicePasswordService>().ReadAllAsync());
	}

	[Fact]
	public async Task AddAsync_DeviceWithoutPassword_StoresNoPassword()
	{
		await using FakeShelly shelly = await FakeShelly.StartAsync(MacAddress, password: null);
		await Commands.SaveDiscoveredAsync(MacAddress, shelly.Address, "Plug S Gen3", false);

		Assert.Equal(AddDeviceResult.Added, await AddAsync(Details, "not needed"));
		Assert.Empty(await _database.Get<DevicePasswordService>().ReadAllAsync());
	}

	[Fact]
	public async Task AddAsync_PasswordSetAfterDiscovery_IsAskedForNextTime()
	{
		await using FakeShelly shelly = await FakeShelly.StartAsync(MacAddress, Password);
		await Commands.SaveDiscoveredAsync(MacAddress, shelly.Address, "Plug S Gen3", false);

		Assert.Equal(AddDeviceResult.PasswordMissing, await AddAsync(Details, null));
		Assert.True((await Queries.FindNewAsync(MacAddress))?.NeedsPassword);
	}

	[Fact]
	public async Task AddAsync_AddressOfAnotherDevice_IsUnreachable()
	{
		await using FakeShelly shelly = await FakeShelly.StartAsync("AABBCCDDEE00", Password);
		await Commands.SaveDiscoveredAsync(MacAddress, shelly.Address, "Plug S Gen3", true);

		Assert.Equal(AddDeviceResult.Unreachable, await AddAsync(Details, Password));
	}

	[Fact]
	public async Task AddAsync_SomethingElseAnswers_IsUnreachable()
	{
		await using FakeShelly router = await FakeShelly.StartOtherDeviceAsync();
		await Commands.SaveDiscoveredAsync(MacAddress, router.Address, "Plug S Gen3", true);

		Assert.Equal(AddDeviceResult.Unreachable, await AddAsync(Details, Password));
	}

	[Fact]
	public async Task AddAsync_CancelledDuringTheCheck_StoresNothing()
	{
		using CancellationTokenSource source = new();
		await using FakeShelly        shelly = await FakeShelly.StartAsync(MacAddress, Password);
		shelly.OnStatusRequest = source.CancelAsync;
		await Commands.SaveDiscoveredAsync(MacAddress, shelly.Address, "Plug S Gen3", true);

		await Assert.ThrowsAnyAsync<OperationCanceledException>(
			() => Devices.AddAsync(MacAddress, Details, Password, source.Token));

		Assert.Single(await Queries.ReadNewAsync());
	}

	[Theory]
	[InlineData("127.0.0.1:1")]
	[InlineData(null)]
	public async Task AddAsync_NoAnswer_IsUnreachable(string? address)
	{
		await Commands.SaveDiscoveredAsync(MacAddress, address, "Plug S Gen3", true);

		Assert.Equal(AddDeviceResult.Unreachable, await AddAsync(Details, Password));
	}

	[Theory]
	[InlineData(" ", 1)]
	[InlineData("A name with more than the forty characters", 1)]
	[InlineData("Desk", 100)]
	[InlineData("Desk", -1)]
	public async Task AddAsync_InvalidDetails_IsRejected(string name, int number)
	{
		await Commands.SaveDiscoveredAsync(MacAddress, "127.0.0.1:1", "Plug S Gen3", true);
		DeviceDetails details = new(name, "plug", number);

		Assert.Equal(AddDeviceResult.InvalidDetails, await AddAsync(details, Password));
	}

	[Fact]
	public async Task ReadNewAsync_LeavesOutDevicesWithoutIpAddress()
	{
		await Commands.SaveDiscoveredAsync(MacAddress, null, "BLU TRV", false);
		await Commands.SaveDiscoveredAsync("AABBCCDDEE00", "192.168.1.10", "Plug S Gen3", false);

		Assert.Equal("AABBCCDDEE00", Assert.Single(await Queries.ReadNewAsync()).MacAddress);
	}

	[Fact]
	public async Task IgnoreAsync_DeviceIsNotOfferedAgain()
	{
		await Commands.SaveDiscoveredAsync(MacAddress, "127.0.0.1:1", "Plug S Gen3", true);

		Assert.Equal(1, await Commands.IgnoreAsync(MacAddress));
		await Commands.SaveDiscoveredAsync(MacAddress, "127.0.0.1:2", "Plug S Gen3", true);

		Assert.Empty(await Queries.ReadNewAsync());
		Assert.Equal(AddDeviceResult.NotNew, await AddAsync(Details, Password));
	}

	public async ValueTask DisposeAsync()
	{
		await _database.DisposeAsync();
	}

	private Task<AddDeviceResult> AddAsync(DeviceDetails details, string? password)
	{
		return Devices.AddAsync(MacAddress, details, password, TestContext.Current.CancellationToken);
	}
}
