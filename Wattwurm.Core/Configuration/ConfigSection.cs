using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using YamlDotNet.RepresentationModel;

namespace Wattwurm.Core.Configuration;

/// <summary>
///		A group of settings in the config file.
///		Messages never contain the value, it could be a password or the encryption key.
/// </summary>
internal class ConfigSection(YamlMappingNode node, string filePath, string prefix = "")
{
	/// <summary>
	///		Reads a nested group of settings.
	/// </summary>
	public ConfigSection GetSection(string name)
	{
		if (GetNode(name) is not YamlMappingNode section)
		{
			throw CreateError(name, "has to contain settings");
		}

		return new ConfigSection(section, filePath, $"{prefix}{name}.");
	}

	/// <summary>
	///		Reads a single value as text.
	/// </summary>
	public string GetText(string name)
	{
		if (GetNode(name) is not YamlScalarNode { Value: { } value })
		{
			throw CreateError(name, "has to be a single value");
		}

		return value;
	}

	/// <summary>
	///		Reads a whole number and checks that it is in the range. Both limits are allowed.
	/// </summary>
	public int GetNumber(string name, int minimum, int maximum)
	{
		bool isNumber = int.TryParse(GetText(name), NumberStyles.None, CultureInfo.InvariantCulture, out int number);
		if (!isNumber || number < minimum || number > maximum)
		{
			throw CreateError(name, $"has to be a number from {minimum} to {maximum}");
		}

		return number;
	}

	/// <summary>
	///		Reads <c>true</c> or <c>false</c>.
	/// </summary>
	public bool GetBoolean(string name)
	{
		return GetText(name) switch
		{
			"true" => true,
			"false" => false,
			_ => throw CreateError(name, "has to be true or false")
		};
	}

	/// <summary>
	///		Reads a list of single values.
	/// </summary>
	public List<string> GetList(string name)
	{
		if (GetNode(name) is not YamlSequenceNode sequence || sequence.Any(entry => entry is not YamlScalarNode))
		{
			throw CreateError(name, "has to be a list");
		}

		return sequence.Select(entry => ((YamlScalarNode)entry).Value ?? "").ToList();
	}

	/// <summary>
	///		Creates an exception that names the file and the setting.
	/// </summary>
	public ConfigException CreateError(string name, string problem)
	{
		return new ConfigException($"{filePath}: {prefix}{name} {problem}");
	}

	/// <summary>
	///		Checks whether an optional setting has a value.
	/// </summary>
	public bool HasValue(string name)
	{
		return FindNode(name) is not null;
	}

	/// <summary>
	///		Finds the node of a setting and checks that it has a value.
	/// </summary>
	private YamlNode GetNode(string name)
	{
		return FindNode(name) ?? throw CreateError(name, "is missing");
	}

	/// <summary>
	///		Finds the node of a setting.
	/// </summary>
	/// <returns>The node, or <c>null</c> if the setting is missing or empty.</returns>
	private YamlNode? FindNode(string name)
	{
		node.Children.TryGetValue(new YamlScalarNode(name), out YamlNode? value);

		return value is YamlScalarNode { Value: null or "" } ? null : value;
	}
}
