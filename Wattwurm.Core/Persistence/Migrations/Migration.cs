using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Wattwurm.Core.Persistence.Migrations;

public record Migration(string Name, string Sql)
{
	private const string ResourcePrefix = "Migrations/";

	public static IReadOnlyList<Migration> ReadEmbedded()
	{
		return typeof(Migration).Assembly
			.GetManifestResourceNames()
			.Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
			.Select(ReadResource)
			.ToList();
	}

	private static Migration ReadResource(string resourceName)
	{
		Assembly           assembly = typeof(Migration).Assembly;
		using StreamReader reader   = new(assembly.GetManifestResourceStream(resourceName)!);

		return new Migration(resourceName[ResourcePrefix.Length..], reader.ReadToEnd());
	}
}
