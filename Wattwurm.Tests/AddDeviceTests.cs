using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Wattwurm.Core.Persistence.Commands;
using Wattwurm.Core.Users;
using Xunit;

namespace Wattwurm.Tests;

public sealed class AddDeviceTests(AppFactory factory)
	: IClassFixture<AppFactory>,
		IAsyncLifetime
{
	private const string MacAddress = "AABBCCDDEEFF";

	private const string Url = $"/devices/new/{MacAddress}";

	private const string Password = "secret";

	private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

	public async ValueTask InitializeAsync()
	{
		await using NpgsqlCommand command = factory.Services.GetRequiredService<NpgsqlDataSource>()
			.CreateCommand("DELETE FROM devices");
		await command.ExecuteNonQueryAsync(CancellationToken);
	}

	[Fact]
	public async Task Notice_ShowsNewDevicesOnlyToAdmins()
	{
		await DiscoverAsync(MacAddress, "192.168.1.10");
		using HttpClient admin          = await factory.CreateSignedInClientAsync();
		using HttpClient operatorClient = await factory.CreateSignedInClientAsync(UserRole.Operator);

		string adminHtml    = await admin.GetStringAsync("/", CancellationToken);
		string operatorHtml = await operatorClient.GetStringAsync("/", CancellationToken);

		Assert.Contains("New device found", adminHtml);
		Assert.Contains("192.168.1.10", adminHtml);
		Assert.True(adminHtml.IndexOf("New device found", StringComparison.Ordinal)
			< adminHtml.IndexOf("<h1>Devices</h1>", StringComparison.Ordinal));
		Assert.DoesNotContain("New device found", operatorHtml);
		Assert.DoesNotContain(MacAddress, operatorHtml);
	}

	[Fact]
	public async Task Notice_SeveralDevices_ShowsCount()
	{
		await DiscoverAsync(MacAddress, "192.168.1.10");
		await DiscoverAsync("AABBCCDDEE00", "192.168.1.11");
		using HttpClient client = await factory.CreateSignedInClientAsync();

		Assert.Contains("2 new devices found", await client.GetStringAsync("/", CancellationToken));
	}

	[Theory]
	[InlineData(UserRole.Viewer)]
	[InlineData(UserRole.Operator)]
	public async Task Endpoints_WithoutAdminRole_AreForbidden(UserRole role)
	{
		await DiscoverAsync(MacAddress, "192.168.1.10");
		using HttpClient client = await factory.CreateSignedInClientAsync(role);

		using HttpResponseMessage dialog = await client.GetAsync(Url, CancellationToken);
		using HttpResponseMessage add    = await AddAsync(client, Password);
		using HttpResponseMessage ignore = await client.PostAsync($"{Url}/ignore", null, CancellationToken);

		Assert.Equal(HttpStatusCode.Forbidden, dialog.StatusCode);
		Assert.Equal(HttpStatusCode.Forbidden, add.StatusCode);
		Assert.Equal(HttpStatusCode.Forbidden, ignore.StatusCode);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Dialog_AsksForPasswordOnlyIfTheDeviceHasOne(bool needsPassword)
	{
		await DiscoverAsync(MacAddress, "192.168.1.10", needsPassword);
		using HttpClient client = await factory.CreateSignedInClientAsync();

		string html = await client.GetStringAsync(Url, CancellationToken);

		Assert.Contains("name=\"name\"", html);
		Assert.Equal(needsPassword, html.Contains("name=\"password\""));
		Assert.Contains("value=\"plug\" aria-label=\"Plug\" checked", html);
	}

	[Fact]
	public async Task Add_WrongThenRightPassword_AddsTheDevice()
	{
		await using FakeShelly shelly = await FakeShelly.StartAsync(MacAddress, Password);
		await DiscoverAsync(MacAddress, shelly.Address);
		using HttpClient client = await factory.CreateSignedInClientAsync();

		using HttpResponseMessage wrong = await AddAsync(client, "wrong");
		using HttpResponseMessage right = await AddAsync(client, Password);

		string error = await wrong.Content.ReadAsStringAsync(CancellationToken);
		Assert.Equal(HttpStatusCode.UnprocessableEntity, wrong.StatusCode);
		Assert.Contains("The device rejects this password.", error);
		Assert.Equal("true", right.Headers.GetValues("HX-Refresh").Single());
		string html = await client.GetStringAsync("/", CancellationToken);
		Assert.Contains("Prod server", html);
		Assert.DoesNotContain("New device found", html);
	}

	[Fact]
	public async Task Ignore_RemovesTheNotice()
	{
		await DiscoverAsync(MacAddress, "192.168.1.10");
		using HttpClient client = await factory.CreateSignedInClientAsync();

		using HttpResponseMessage response = await client.PostAsync($"{Url}/ignore", null, CancellationToken);

		Assert.Equal("true", response.Headers.GetValues("HX-Refresh").Single());
		Assert.DoesNotContain("New device found", await client.GetStringAsync("/", CancellationToken));
	}

	public ValueTask DisposeAsync()
	{
		return ValueTask.CompletedTask;
	}

	private static async Task<HttpResponseMessage> AddAsync(HttpClient client, string password)
	{
		using FormUrlEncodedContent form = new(new Dictionary<string, string>
		{
			["name"] = "Prod server",
			["icon"] = "server",
			["number"] = "",
			["password"] = password
		});

		return await client.PostAsync($"{Url}/add", form, CancellationToken);
	}

	private async Task DiscoverAsync(string macAddress, string ipAddress, bool needsPassword = true)
	{
		await using AsyncServiceScope scope   = factory.Services.CreateAsyncScope();
		var                           devices = scope.ServiceProvider.GetRequiredService<IDeviceCommands>();
		await devices.SaveDiscoveredAsync(macAddress, ipAddress, "Plug S Gen3", needsPassword);
	}
}
