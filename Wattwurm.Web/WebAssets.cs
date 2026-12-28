using System;
using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace Wattwurm.Web;

/// <summary>
///		Provides the static files and icons that are embedded in the binary.
/// </summary>
public static class WebAssets
{
	/// <summary>
	///		The path under which the static files are served.
	/// </summary>
	private const string RequestPath = "/assets";

	/// <summary>
	///		The query parameter with the version of a file.
	/// </summary>
	private const string VersionParameter = "v";

	/// <summary>
	///		All embedded files.
	///		<c>ManifestEmbeddedFileProvider</c> needs the XML classes, which add 5 MB to the native binary.
	/// </summary>
	private static readonly EmbeddedFileProvider EmbeddedFiles = new(typeof(WebAssets).Assembly, "Wattwurm.Web");

	/// <summary>
	///		The URLs that have already been created, by path.
	/// </summary>
	private static readonly ConcurrentDictionary<string, string> Urls = new();

	/// <summary>
	///		The icons that have already been read, by name.
	/// </summary>
	private static readonly ConcurrentDictionary<string, HtmlString> Icons = new();

	/// <summary>
	///		The logo as inline SVG.
	/// </summary>
	public static HtmlString Logo { get; } = CreateSvg("logo", "0 0 200 200", "Assets/logo.svg");

	/// <summary>
	///		Returns an icon as inline SVG.
	/// </summary>
	public static HtmlString Icon(string name)
	{
		return Icons.GetOrAdd(name, static name => CreateSvg("icon", "0 0 24 24", $"Icons/{name}.svg"));
	}

	/// <summary>
	///		Returns the URL of a static file. It changes with the content, so browsers can cache the file permanently.
	/// </summary>
	public static string Url(string path)
	{
		return Urls.GetOrAdd(path, static path => $"{RequestPath}/{path}?{VersionParameter}={ComputeVersion(path)}");
	}

	/// <summary>
	///		Creates the options for serving the static files.
	/// </summary>
	internal static StaticFileOptions CreateStaticFileOptions()
	{
		return new StaticFileOptions
		{
			FileProvider      = new EmbeddedFileProvider(typeof(WebAssets).Assembly, "Wattwurm.Web.Assets"),
			RequestPath       = RequestPath,
			OnPrepareResponse = SetCacheControl
		};
	}

	/// <summary>
	///		Lets browsers cache a file permanently if the URL contains its version.
	/// </summary>
	private static void SetCacheControl(StaticFileResponseContext context)
	{
		bool isVersioned = context.Context.Request.Query.ContainsKey(VersionParameter);
		context.Context.Response.Headers.CacheControl = isVersioned ? "public, max-age=31536000, immutable" : "no-cache";
	}

	/// <summary>
	///		Computes the version of a file from its content.
	/// </summary>
	private static string ComputeVersion(string path)
	{
		using Stream stream = OpenRead($"Assets/{path}");

		return Convert.ToHexStringLower(SHA256.HashData(stream))[..12];
	}

	/// <summary>
	///		Replaces the svg element of the file, so that the CSS of the page controls size and colours.
	/// </summary>
	private static HtmlString CreateSvg(string cssClass, string viewBox, string path)
	{
		using StreamReader reader       = new(OpenRead(path));
		string             svg          = reader.ReadToEnd();
		int                contentStart = svg.IndexOf('>', svg.IndexOf("<svg", StringComparison.Ordinal)) + 1;
		int                contentEnd   = svg.LastIndexOf("</svg>", StringComparison.Ordinal);
		string             content      = svg[contentStart..contentEnd].Trim();

		return new HtmlString($"""<svg class="{cssClass}" viewBox="{viewBox}" aria-hidden="true">{content}</svg>""");
	}

	/// <summary>
	///		Opens an embedded file.
	/// </summary>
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
