using System;
using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace Wattwurm.Web;

public static class WebAssets
{
	private const string RequestPath = "/assets";

	private const string VersionParameter = "v";

	// ManifestEmbeddedFileProvider needs the XML classes, which add 5 MB to the native binary.
	private static readonly EmbeddedFileProvider EmbeddedFiles = new(typeof(WebAssets).Assembly, "Wattwurm.Web");

	private static readonly ConcurrentDictionary<string, string> Urls = new();

	private static readonly ConcurrentDictionary<string, HtmlString> Icons = new();

	public static HtmlString Logo { get; } = CreateSvg("logo", "0 0 200 200", "Assets/logo.svg");

	public static HtmlString Icon(string name)
	{
		return Icons.GetOrAdd(name, static name => CreateSvg("icon", "0 0 24 24", $"Icons/{name}.svg"));
	}

	public static string Url(string path)
	{
		return Urls.GetOrAdd(path, static path => $"{RequestPath}/{path}?{VersionParameter}={ComputeVersion(path)}");
	}

	internal static StaticFileOptions CreateStaticFileOptions()
	{
		return new StaticFileOptions
		{
			FileProvider      = new EmbeddedFileProvider(typeof(WebAssets).Assembly, "Wattwurm.Web.Assets"),
			RequestPath       = RequestPath,
			OnPrepareResponse = SetCacheControl
		};
	}

	private static void SetCacheControl(StaticFileResponseContext context)
	{
		bool isVersioned = context.Context.Request.Query.ContainsKey(VersionParameter);
		context.Context.Response.Headers.CacheControl = isVersioned ? "public, max-age=31536000, immutable" : "no-cache";
	}

	private static string ComputeVersion(string path)
	{
		using Stream stream = OpenRead($"Assets/{path}");

		return Convert.ToHexStringLower(SHA256.HashData(stream))[..12];
	}

	// Replaces the svg element of the file, so that the CSS of the page controls size and colours.
	private static HtmlString CreateSvg(string cssClass, string viewBox, string path)
	{
		using StreamReader reader       = new(OpenRead(path));
		string             svg          = reader.ReadToEnd();
		int                contentStart = svg.IndexOf('>', svg.IndexOf("<svg", StringComparison.Ordinal)) + 1;
		int                contentEnd   = svg.LastIndexOf("</svg>", StringComparison.Ordinal);
		string             content      = svg[contentStart..contentEnd].Trim();

		return new HtmlString($"""<svg class="{cssClass}" viewBox="{viewBox}" aria-hidden="true">{content}</svg>""");
	}

	private static Stream OpenRead(string path)
	{
		IFileInfo file = EmbeddedFiles.GetFileInfo(path);
		if (!file.Exists)
		{
			throw new FileNotFoundException($"'{path}' is not embedded in the binary.", path);
		}

		return file.CreateReadStream();
	}
}
