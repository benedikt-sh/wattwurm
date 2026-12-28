using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Wattwurm.Server;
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

	[Theory]
	[InlineData("/")]
	[InlineData("/unknown")]
	[InlineData("/assets/unknown.css")]
	public async Task Get_WithoutSession_RedirectsToSignIn(string url)
	{
		using HttpClient client = factory.CreateClient(NoRedirects);

		await AssertRedirectsAsync(client, url, "/sign-in");
	}

	[Fact]
	public async Task Get_FromHtmxWithoutSession_RedirectsTheWholePage()
	{
		using HttpClient client = factory.CreateClient(NoRedirects);
		client.DefaultRequestHeaders.Add("HX-Request", "true");

		using HttpResponseMessage response = await client.GetAsync("/", CancellationToken);

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
		Assert.Equal("/sign-in", response.Headers.GetValues("HX-Redirect").Single());
	}

	[Theory]
	[InlineData("/health")]
	[InlineData("/sign-in")]
	[InlineData("/assets/app.css")]
	public async Task Get_PublicPage_NeedsNoSession(string url)
	{
		using HttpClient client = factory.CreateClient(NoRedirects);

		using HttpResponseMessage response = await client.GetAsync(url, CancellationToken);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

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

		using HttpResponseMessage wrongName     = await AppFactory.SignInAsync(client, "berta", AppFactory.Password);
		using HttpResponseMessage wrongPassword = await AppFactory.SignInAsync(client, "anna", "wrong horse battery");

		string wrongNameHtml     = await wrongName.Content.ReadAsStringAsync(CancellationToken);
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

	[Fact]
	public async Task Session_SurvivesRestart()
	{
		await factory.CreateUserAsync();
		string cookie = await SignInAndGetCookieAsync();

		await using WebApplicationFactory<Program> restartedApp = factory.WithWebHostBuilder(_ => { });
		using HttpClient                           client       = restartedApp.CreateClient(NoRedirects);
		client.DefaultRequestHeaders.Add("Cookie", cookie);
		using HttpResponseMessage response = await client.GetAsync("/", CancellationToken);

		Assert.NotSame(factory.Services, restartedApp.Services);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Fact]
	public async Task Session_DeletedFromDatabase_EndsWithTheNextRequest()
	{
		using HttpClient          client   = await factory.CreateSignedInClientAsync();
		using HttpResponseMessage response = await client.GetAsync("/", CancellationToken);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);

		await ExecuteAsync("DELETE FROM sessions");

		await AssertRedirectsAsync(client, "/", "/sign-in");
	}

	[Fact]
	public async Task Session_CloseToExpiry_IsExtended()
	{
		using HttpClient client = await factory.CreateSignedInClientAsync();
		await ExecuteAsync("UPDATE sessions SET \"ExpiresAt\" = now() + interval '1 minute'");

		using HttpResponseMessage first  = await client.GetAsync("/", CancellationToken);
		using HttpResponseMessage second = await client.GetAsync("/", CancellationToken);

		Assert.Contains("; max-age=2592000", first.Headers.GetValues("Set-Cookie").Single());
		Assert.False(second.Headers.Contains("Set-Cookie"));
	}

	[Fact]
	public async Task SignOut_EndsTheSessionOnTheServer()
	{
		await factory.CreateUserAsync();
		string           cookie = await SignInAndGetCookieAsync();
		using HttpClient client = factory.CreateClient(NoRedirects);
		client.DefaultRequestHeaders.Add("Cookie", cookie);

		using HttpResponseMessage response = await client.PostAsync("/sign-out", null, CancellationToken);

		Assert.Equal("/sign-in", response.Headers.Location?.OriginalString);
		string cookieHeader = response.Headers.GetValues("Set-Cookie").Single();
		Assert.StartsWith("wattwurm_session=; expires=Thu, 01 Jan 1970", cookieHeader);
		await AssertRedirectsAsync(client, "/", "/sign-in");
	}

	[Theory]
	[InlineData("/sign-in", "Sec-Fetch-Site", "cross-site")]
	[InlineData("/sign-out", "Sec-Fetch-Site", "cross-site")]
	[InlineData("/sign-out", "Origin", "http://example.com")]
	public async Task Post_FromOtherOrigin_IsRejected(string url, string header, string value)
	{
		using HttpClient client = await factory.CreateSignedInClientAsync();
		client.DefaultRequestHeaders.Add(header, value);

		using HttpResponseMessage response = await client.PostAsync(url, null, CancellationToken);

		Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
	}

	[Fact]
	public async Task SignIn_WithSession_EndsTheReplacedSession()
	{
		await factory.CreateUserAsync();
		string           replacedCookie = await SignInAndGetCookieAsync();
		using HttpClient client         = factory.CreateClient(NoRedirects);
		client.DefaultRequestHeaders.Add("Cookie", replacedCookie);

		using HttpResponseMessage response =
			await AppFactory.SignInAsync(client, AppFactory.UserName, AppFactory.Password);

		using HttpClient clientWithReplacedCookie = factory.CreateClient(NoRedirects);
		clientWithReplacedCookie.DefaultRequestHeaders.Add("Cookie", replacedCookie);
		Assert.Equal("/", response.Headers.Location?.OriginalString);
		await AssertRedirectsAsync(clientWithReplacedCookie, "/", "/sign-in");
	}

	private static async Task AssertRedirectsAsync(HttpClient client, string url, string expectedLocation)
	{
		using HttpResponseMessage response = await client.GetAsync(url, CancellationToken);

		Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
		Assert.Equal(expectedLocation, response.Headers.Location?.OriginalString);
	}

	private async Task<string> SignInAndGetCookieAsync()
	{
		using HttpClient client = factory.CreateClient(NoRedirects);
		using HttpResponseMessage response =
			await AppFactory.SignInAsync(client, AppFactory.UserName, AppFactory.Password);

		return response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
	}

	private async Task ExecuteAsync(string sql)
	{
		NpgsqlDataSource          dataSource = factory.Services.GetRequiredService<NpgsqlDataSource>();
		await using NpgsqlCommand command    = dataSource.CreateCommand(sql);
		await command.ExecuteNonQueryAsync(CancellationToken);
	}
}
