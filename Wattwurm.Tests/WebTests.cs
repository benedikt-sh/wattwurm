using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Wattwurm.Server;
using Wattwurm.Web;
using Xunit;

namespace Wattwurm.Tests;

public partial class WebTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
	[Fact]
	public async Task GetRoot_ReturnsDevicesPage()
	{
		string html = await GetPageAsync();

		Assert.Contains("<title>Devices - wattwurm</title>", html);
		Assert.Contains("<h1>Devices</h1>", html);
	}

	[Fact]
	public async Task GetRoot_LoadsFilesOnlyFromOwnAssets()
	{
		List<string> urls = FindFileUrls(await GetPageAsync());

		Assert.Contains(urls, url => url.StartsWith("/assets/app.css?v=", StringComparison.Ordinal));
		Assert.Contains(urls, url => url.StartsWith("/assets/htmx.min.js?v=", StringComparison.Ordinal));
		Assert.Contains(urls, url => url.StartsWith("/assets/fonts/", StringComparison.Ordinal));
		Assert.All(urls, url => Assert.StartsWith("/assets/", url));
	}

	[Fact]
	public async Task GetAsset_WithVersion_IsCachedPermanently()
	{
		using HttpClient client = factory.CreateClient();

		foreach (string url in FindFileUrls(await GetPageAsync()))
		{
			using HttpResponseMessage response = await client.GetAsync(url, TestContext.Current.CancellationToken);

			Assert.Equal(HttpStatusCode.OK, response.StatusCode);
			Assert.Equal("public, max-age=31536000, immutable", response.Headers.GetValues("Cache-Control").Single());
		}
	}

	[Fact]
	public async Task GetAsset_WithoutVersion_IsRevalidated()
	{
		using HttpClient client = factory.CreateClient();

		using HttpResponseMessage response = await client.GetAsync("/assets/app.css", TestContext.Current.CancellationToken);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.Equal("no-cache", response.Headers.GetValues("Cache-Control").Single());
	}

	[Theory]
	[InlineData("plug")]
	[InlineData("access-point")]
	public void Icon_ReturnsInlineSvg(string name)
	{
		string svg = WebAssets.Icon(name).ToString();

		Assert.StartsWith("""<svg class="icon" viewBox="0 0 24 24" aria-hidden="true"><path""", svg);
		Assert.EndsWith("</svg>", svg);
	}

	private async Task<string> GetPageAsync()
	{
		using HttpClient client = factory.CreateClient();

		return await client.GetStringAsync("/", TestContext.Current.CancellationToken);
	}

	private static List<string> FindFileUrls(string html)
	{
		return FileUrlPattern().Matches(html).Select(match => match.Groups["url"].Value).ToList();
	}

	[GeneratedRegex("""(<link[^>]*href="|<script[^>]*src="|<img[^>]*src="|url\(")(?<url>[^"]+)""")]
	private static partial Regex FileUrlPattern();
}
