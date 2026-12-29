using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Wattwurm.Tests;

// Answers like a Shelly device, including its digest authentication.
public sealed partial class FakeShelly
	: IAsyncDisposable
{
	private const string Realm = "shellyplugsg3-aabbccddeeff";

	private readonly WebApplication _app;

	private readonly string? _password;

	private FakeShelly(WebApplication app, string? password)
	{
		_app      = app;
		_password = password;
	}

	// Runs before the device answers a request that needs the password.
	public Func<Task>? OnStatusRequest { get; set; }

	public string Address => new Uri(_app.Urls.Single()).Authority;

	public static async Task<FakeShelly> StartAsync(string macAddress, string? password)
	{
		WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
		builder.Logging.ClearProviders();
		builder.WebHost.UseUrls("http://127.0.0.1:0");
		FakeShelly shelly      = new(builder.Build(), password);
		string     isProtected = password is null ? "false" : "true";
		shelly._app.MapGet(
			"/rpc/Shelly.GetDeviceInfo",
			() => Results.Text($$"""{"mac":"{{macAddress}}","auth_en":{{isProtected}}}""", "application/json"));
		shelly._app.MapGet("/rpc/Sys.GetStatus", (Delegate)shelly.GetStatusAsync);
		await shelly._app.StartAsync();

		return shelly;
	}

	// Another kind of device, that answers every request with its web page.
	public static async Task<FakeShelly> StartOtherDeviceAsync()
	{
		WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
		builder.Logging.ClearProviders();
		builder.WebHost.UseUrls("http://127.0.0.1:0");
		FakeShelly device = new(builder.Build(), password: null);
		device._app.MapFallback(() => Results.Text("<!DOCTYPE html><title>Router</title>", "text/html"));
		await device._app.StartAsync();

		return device;
	}

	public async ValueTask DisposeAsync()
	{
		await _app.DisposeAsync();
	}

	private async Task<IResult> GetStatusAsync(HttpContext context)
	{
		if (OnStatusRequest is not null)
		{
			await OnStatusRequest();
		}

		string authorization = context.Request.Headers.Authorization.ToString();
		if (_password is not null && !IsAuthorized(authorization))
		{
			context.Response.Headers.WWWAuthenticate =
				$"""Digest qop="auth", realm="{Realm}", nonce="60dc2f36", algorithm=SHA-256""";

			return Results.StatusCode(StatusCodes.Status401Unauthorized);
		}

		return Results.Text("""{"mac":"AABBCCDDEEFF"}""", "application/json");
	}

	private bool IsAuthorized(string authorization)
	{
		string Get(string name)
		{
			return ParameterPattern().Matches(authorization)
				.FirstOrDefault(match => match.Groups["name"].Value == name)?.Groups["value"].Value ?? "";
		}

		string user     = ComputeHash($"admin:{Realm}:{_password}");
		string request  = ComputeHash($"GET:{Get("uri")}");
		string expected = ComputeHash($"{user}:{Get("nonce")}:{Get("nc")}:{Get("cnonce")}:{Get("qop")}:{request}");

		return Get("username") == "admin" && Get("response") == expected;
	}

	private static string ComputeHash(string text)
	{
		return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
	}

	[GeneratedRegex("""(?<name>\w+)="?(?<value>[^",]*)""")]
	private static partial Regex ParameterPattern();
}
