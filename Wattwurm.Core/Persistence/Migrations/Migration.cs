using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Wattwurm.Core.Persistence.Migrations;

/// <summary>
///		A change of the database schema.
/// </summary>
/// <param name="Name">The file name, it determines the order.</param>
/// <param name="Sql">The statements to run.</param>
public record Migration(string Name, string Sql)
{
	/// <summary>
	///		The start of the names of all embedded SQL files.
	/// </summary>
	private const string ResourcePrefix = "Migrations/";

	/// <summary>
	///		Reads all SQL files that are embedded in the binary.
	/// </summary>
	public static IReadOnlyList<Migration> ReadEmbedded()
	{
		return typeof(Migration).Assembly
			.GetManifestResourceNames()
			.Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
			.Select(ReadResource)
			.ToList();
	}

	/// <summary>
	///		Reads a single embedded SQL file.
	/// </summary>
	private static Migration ReadResource(string resourceName)
	{
		Assembly           assembly = typeof(Migration).Assembly;
		using StreamReader reader   = new(assembly.GetManifestResourceStream(resourceName)!);

		return new Migration(resourceName[ResourcePrefix.Length..], reader.ReadToEnd());
	}
}
