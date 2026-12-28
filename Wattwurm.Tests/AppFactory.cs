using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Wattwurm.Core.Users;
using Wattwurm.Server;
using Xunit;

namespace Wattwurm.Tests;

public class AppFactory(PostgresFixture postgres)
	: WebApplicationFactory<Program>
{
	public const string UserName = "anna";

	public const string Password = "correct horse battery";

	private readonly TestConfig _config = new(TestConfig.CreateContent(postgres.CreateDatabase()));

	public async Task<HttpClient> CreateSignedInClientAsync(UserRole role = UserRole.Admin)
	{
		string userName = role == UserRole.Admin ? UserName : role.ToString();
		await CreateUserAsync(userName, role);
		HttpClient client = CreateClient(new WebApplicationFactoryClientOptions
		{
			AllowAutoRedirect = false
		});
		using HttpResponseMessage response = await SignInAsync(client, userName, Password);

		return client;
	}

	public async Task CreateUserAsync(string name = UserName, UserRole role = UserRole.Admin)
	{
		await using AsyncServiceScope scope = Services.CreateAsyncScope();
		UserService                   users = scope.ServiceProvider.GetRequiredService<UserService>();
		await users.CreateAsync(name, Password, role);
	}

	public static async Task<HttpResponseMessage> SignInAsync(HttpClient client, string name, string password)
	{
		using FormUrlEncodedContent form = new(new Dictionary<string, string>
		{
			["name"] = name,
			["password"] = password
		});

		return await client.PostAsync("/sign-in", form, TestContext.Current.CancellationToken);
	}

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseSetting("config", _config.Path);
	}

	protected override void Dispose(bool disposing)
	{
		base.Dispose(disposing);
		if (disposing)
		{
			_config.Dispose();
		}
	}
}
