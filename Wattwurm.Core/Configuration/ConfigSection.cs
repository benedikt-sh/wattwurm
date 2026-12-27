using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using YamlDotNet.RepresentationModel;

namespace Wattwurm.Core.Configuration;

// Messages never contain the value, it could be a password or the encryption key.
internal class ConfigSection(YamlMappingNode node, string filePath, string prefix = "")
{
	public ConfigSection GetSection(string name)
	{
		if (GetNode(name) is not YamlMappingNode section)
		{
			throw CreateError(name, "has to contain settings");
		}

		return new ConfigSection(section, filePath, $"{prefix}{name}.");
	}

	public string GetText(string name)
	{
		if (GetNode(name) is not YamlScalarNode { Value: { } value })
		{
			throw CreateError(name, "has to be a single value");
		}

		return value;
	}

	public int GetNumber(string name, int minimum, int maximum)
	{
		bool isNumber = int.TryParse(GetText(name), NumberStyles.None, CultureInfo.InvariantCulture, out int number);
		if (!isNumber || number < minimum || number > maximum)
		{
			throw CreateError(name, $"has to be a number from {minimum} to {maximum}");
		}

		return number;
	}

	public bool GetBoolean(string name)
	{
		return GetText(name) switch
		{
			"true" => true,
			"false" => false,
			_ => throw CreateError(name, "has to be true or false")
		};
	}

	public List<string> GetList(string name)
	{
		if (GetNode(name) is not YamlSequenceNode sequence || sequence.Any(entry => entry is not YamlScalarNode))
		{
			throw CreateError(name, "has to be a list");
		}

		return sequence.Select(entry => ((YamlScalarNode)entry).Value ?? "").ToList();
	}

	public ConfigException CreateError(string name, string problem)
	{
		return new ConfigException($"{filePath}: {prefix}{name} {problem}");
	}

	public bool HasValue(string name)
	{
		return FindNode(name) is not null;
	}

	private YamlNode GetNode(string name)
	{
		return FindNode(name) ?? throw CreateError(name, "is missing");
	}

	private YamlNode? FindNode(string name)
	{
		node.Children.TryGetValue(new YamlScalarNode(name), out YamlNode? value);

		return value is YamlScalarNode { Value: null or "" } ? null : value;
	}
}
