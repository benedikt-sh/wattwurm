using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Wattwurm.Tests;

public class SignInTests(AppFactory factory)
	: IClassFixture<AppFactory>
{
	private static readonly WebApplicationFactoryClientOptions NoRedirects = new()
	{
		AllowAutoRedirect = false
	};

	private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

	[Fact]
	public async Task SignIn_ValidUser_ReachesDevices()
	{
		await factory.CreateUserAsync();
		using HttpClient client = factory.CreateClient();

		using HttpResponseMessage response = await AppFactory.SignInAsync(client, "Anna", AppFactory.Password);

		string html = await response.Content.ReadAsStringAsync(CancellationToken);
		Assert.Contains("<h1>Devices</h1>", html);
		Assert.Contains(AppFactory.UserName, html);
		Assert.Equal("no-store", response.Headers.GetValues("Cache-Control").Single());
	}

	[Fact]
	public async Task SignIn_WrongNameOrPassword_ShowsTheSameError()
	{
		await factory.CreateUserAsync();
		using HttpClient client = factory.CreateClient(NoRedirects);

		using HttpResponseMessage wrongName = await AppFactory.SignInAsync(client, "berta", AppFactory.Password);
		using HttpResponseMessage wrongPassword = await AppFactory.SignInAsync(client, "anna", "wrong horse battery");

		string wrongNameHtml = await wrongName.Content.ReadAsStringAsync(CancellationToken);
		string wrongPasswordHtml = await wrongPassword.Content.ReadAsStringAsync(CancellationToken);
		Assert.Equal(HttpStatusCode.BadRequest, wrongName.StatusCode);
		Assert.Equal(HttpStatusCode.BadRequest, wrongPassword.StatusCode);
		Assert.Contains("Wrong username or password", wrongNameHtml);
		Assert.Equal(wrongNameHtml.Replace("berta", "anna"), wrongPasswordHtml);
		Assert.False(wrongPassword.Headers.Contains("Set-Cookie"));
	}

	[Fact]
	public async Task SignIn_EmptyForm_ShowsTheError()
	{
		using HttpClient client = factory.CreateClient(NoRedirects);

		using HttpResponseMessage response = await AppFactory.SignInAsync(client, "", "");

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
	}

	[Theory]
	[InlineData("http", false)]
	[InlineData("https", true)]
	public async Task SignIn_SetsProtectedCookie(string protocol, bool isSecure)
	{
		await factory.CreateUserAsync();
		using HttpClient client = factory.CreateClient(NoRedirects);
		client.DefaultRequestHeaders.Add("X-Forwarded-Proto", protocol);

		using HttpResponseMessage response =
			await AppFactory.SignInAsync(client, AppFactory.UserName, AppFactory.Password);

		string cookie = response.Headers.GetValues("Set-Cookie").Single();
		Assert.Contains("; max-age=2592000", cookie);
		Assert.Contains("; httponly", cookie);
		Assert.Contains("; samesite=lax", cookie);
		Assert.Equal(isSecure, cookie.Contains("; secure"));
	}

	[Fact]
	public async Task GetSignIn_WithSession_RedirectsToDevices()
	{
		using HttpClient client = await factory.CreateSignedInClientAsync();

		await AssertRedirectsAsync(client, "/sign-in", "/");
	}

	private static async Task AssertRedirectsAsync(HttpClient client, string url, string expectedLocation)
	{
		using HttpResponseMessage response = await client.GetAsync(url, CancellationToken);

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal(expectedLocation, response.Headers.Location?.OriginalString);
	}
}
