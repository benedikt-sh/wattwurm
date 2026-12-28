using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Wattwurm.Core.Configuration;

public static class ConfigFile
{
	private const int EncryptionKeyLength = 32;

	private const int DefaultMaxSessionsPerUser = 4;

	private const int MinutesPerDay = 24 * 60;

	public static AppConfig Read(string path)
	{
		ConfigSection root = ReadRoot(path);

		return new AppConfig
		{
			ListenAddress = GetEndPoint(root, "listen_address"),
			EncryptionKey = GetEncryptionKey(root, "encryption_key"),
			MaxSessionsPerUser = root.HasValue("max_sessions_per_user")
				? root.GetNumber("max_sessions_per_user", 1, 100)
				: DefaultMaxSessionsPerUser,
			Database  = GetDatabase(root.GetSection("database")),
			Discovery = GetDiscovery(root.GetSection("discovery"))
		};
	}

	private static DatabaseConfig GetDatabase(ConfigSection section)
	{
		return new DatabaseConfig
		{
			Host     = section.GetText("host"),
			Port     = section.GetNumber("port", 1, IPEndPoint.MaxPort),
			Name     = section.GetText("name"),
			User     = section.GetText("user"),
			Password = section.GetText("password")
		};
	}

	private static DiscoveryConfig GetDiscovery(ConfigSection section)
	{
		return new DiscoveryConfig
		{
			Mdns     = section.GetBoolean("mdns"),
			Subnets  = GetSubnets(section, "subnets"),
			Interval = TimeSpan.FromMinutes(section.GetNumber("interval_minutes", 1, MinutesPerDay))
		};
	}

	// Uses the YAML nodes directly, because the object mapping of YamlDotNet needs reflection.
	private static ConfigSection ReadRoot(string path)
	{
		YamlStream yaml = [];
		try
		{
			using StreamReader reader = new(path);
			yaml.Load(reader);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			throw new ConfigException($"{path}: cannot be read. {exception.Message}", exception);
		}
		catch (AnchorNotFoundException exception)
		{
			// The line is not known here, and the original message contains the value.
			throw new ConfigException($"{path}: is not valid YAML, a value that starts with * needs quotes", exception);
		}
		catch (YamlException exception)
		{
			throw new ConfigException($"{path}: is not valid YAML in line {exception.Start.Line}", exception);
		}

		if (yaml.Documents is not [{ RootNode: YamlMappingNode root }])
		{
			throw new ConfigException($"{path}: has to contain settings");
		}

		return new ConfigSection(root, path);
	}

	private static IPEndPoint GetEndPoint(ConfigSection section, string name)
	{
		// An address without a port is parsed as port 0.
		if (!IPEndPoint.TryParse(section.GetText(name), out IPEndPoint? endPoint) || endPoint.Port == 0)
		{
			throw section.CreateError(name, "has to be an IP address with a port, e.g. 0.0.0.0:5000");
		}

		return endPoint;
	}

	private static byte[] GetEncryptionKey(ConfigSection section, string name)
	{
		byte[] key      = new byte[EncryptionKeyLength];
		bool   isBase64 = Convert.TryFromBase64String(section.GetText(name), key, out int length);
		if (!isBase64 || length != EncryptionKeyLength)
		{
			throw section.CreateError(name, $"has to be {EncryptionKeyLength} bytes, Base64 encoded");
		}

		return key;
	}

	private static List<IPNetwork> GetSubnets(ConfigSection section, string name)
	{
		List<IPNetwork> subnets = [];
		foreach (string entry in section.GetList(name))
		{
			if (!IPNetwork.TryParse(entry, out IPNetwork subnet))
			{
				throw section.CreateError(name, "has to be a list of subnets, e.g. 192.168.1.0/24");
			}

			subnets.Add(subnet);
		}

		return subnets;
	}
}
