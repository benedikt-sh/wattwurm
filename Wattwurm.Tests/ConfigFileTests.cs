using System;
using System.IO;
using System.Linq;
using System.Net;
using Wattwurm.Core.Configuration;
using Xunit;

namespace Wattwurm.Tests;

public class ConfigFileTests
{
	[Fact]
	public void Read_ValidFile_ReturnsAllSettings()
	{
		AppConfig config = Read(TestConfig.Content);

		Assert.Equal(new IPEndPoint(IPAddress.Loopback, 5000), config.ListenAddress);
		Assert.Equal(Enumerable.Range(0, 32).Select(number => (byte)number), config.EncryptionKey);
		Assert.Equal("localhost", config.Database.Host);
		Assert.Equal(5432, config.Database.Port);
		Assert.Equal("wattwurm", config.Database.Name);
		Assert.Equal("wattwurm", config.Database.User);
		Assert.Equal("secret", config.Database.Password);
		Assert.True(config.Discovery.Mdns);
		Assert.Equal([IPNetwork.Parse("192.168.1.0/24"), IPNetwork.Parse("10.0.0.0/16")], config.Discovery.Subnets);
		Assert.Equal(TimeSpan.FromMinutes(5), config.Discovery.Interval);
	}

	[Theory]
	[InlineData("listen_address")]
	[InlineData("encryption_key")]
	[InlineData("database.host")]
	[InlineData("database.port")]
	[InlineData("database.name")]
	[InlineData("database.user")]
	[InlineData("database.password")]
	[InlineData("discovery.mdns")]
	[InlineData("discovery.interval_minutes")]
	public void Read_MissingSetting_NamesTheSetting(string setting)
	{
		string   key              = $"{setting.Split('.').Last()}:";
		string[] lines            = TestConfig.Content.Split('\n');
		string   line             = lines.Single(line => line.Trim().StartsWith(key, StringComparison.Ordinal));
		string   lineWithoutValue = line[..(line.IndexOf(':') + 1)];

		Assert.EndsWith($": {setting} is missing", ReadError(TestConfig.Content.Replace(line, "")));
		Assert.EndsWith($": {setting} is missing", ReadError(TestConfig.Content.Replace(line, lineWithoutValue)));
	}

	[Theory]
	[InlineData("127.0.0.1:5000", "localhost:5000", "listen_address has to be an IP address with a port")]
	[InlineData("127.0.0.1:5000", "127.0.0.1", "listen_address has to be an IP address with a port")]
	[InlineData("port: 5432", "port: 0", "database.port has to be a number from 1 to 65535")]
	[InlineData("port: 5432", "port: 65536", "database.port has to be a number from 1 to 65535")]
	[InlineData("port: 5432", "port: abc", "database.port has to be a number from 1 to 65535")]
	[InlineData("host: localhost", "host: [localhost]", "database.host has to be a single value")]
	[InlineData("mdns: true", "mdns: maybe", "discovery.mdns has to be true or false")]
	[InlineData("10.0.0.0/16", "10.0.0.0/33", "discovery.subnets has to be a list of subnets")]
	[InlineData("minutes: 5", "minutes: 0", "discovery.interval_minutes has to be a number from 1 to 1440")]
	public void Read_InvalidValue_NamesTheSetting(string value, string invalidValue, string message)
	{
		Assert.Contains($": {message}", ReadError(TestConfig.Content.Replace(value, invalidValue)));
	}

	[Theory]
	[InlineData("not Base64")]
	[InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHg==")]
	[InlineData("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8g")]
	public void Read_InvalidEncryptionKey_IsNotPartOfTheMessage(string key)
	{
		string message = ReadError(TestConfig.Content.Replace("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=", key));

		Assert.EndsWith(": encryption_key has to be 32 bytes, Base64 encoded", message);
		Assert.DoesNotContain(key, message);
	}

	[Theory]
	[InlineData("", 4)]
	[InlineData("max_sessions_per_user:", 4)]
	[InlineData("max_sessions_per_user: 1", 1)]
	public void Read_MaxSessionsPerUser_IsOptional(string line, int expected)
	{
		Assert.Equal(expected, Read($"{line}\n{TestConfig.Content}").MaxSessionsPerUser);
	}

	[Theory]
	[InlineData("0")]
	[InlineData("many")]
	public void Read_InvalidMaxSessionsPerUser_NamesTheSetting(string value)
	{
		string message = ReadError($"max_sessions_per_user: {value}\n{TestConfig.Content}");

		Assert.EndsWith(": max_sessions_per_user has to be a number from 1 to 100", message);
	}

	[Fact]
	public void Read_EmptySubnets_ReturnsNoSubnets()
	{
		const string subnets = "subnets:\n    - 192.168.1.0/24\n    - 10.0.0.0/16";

		AppConfig config = Read(TestConfig.Content.Replace(subnets, "subnets: []"));

		Assert.Empty(config.Discovery.Subnets);
	}

	[Theory]
	[InlineData("")]
	[InlineData("just text")]
	[InlineData("database: [")]
	public void Read_NoSettings_NamesTheFile(string content)
	{
		using TestConfig file = new(content);

		ConfigException exception = Assert.Throws<ConfigException>(() => ConfigFile.Read(file.Path));

		Assert.StartsWith(file.Path, exception.Message);
	}

	[Theory]
	[InlineData("*secret", "is not valid YAML, a value that starts with * needs quotes")]
	[InlineData("secret: secret", "is not valid YAML in line 8")]
	[InlineData("\"secret", "is not valid YAML in line 8")]
	public void Read_InvalidYaml_DoesNotShowTheValue(string password, string problem)
	{
		string message = ReadError(TestConfig.Content.Replace("password: secret", $"password: {password}"));

		Assert.EndsWith($": {problem}", message);
	}

	[Fact]
	public void Read_MissingFile_NamesTheFile()
	{
		string path = Path.Combine(Path.GetTempPath(), "missing", "config.yml");

		ConfigException exception = Assert.Throws<ConfigException>(() => ConfigFile.Read(path));

		Assert.StartsWith(path, exception.Message);
	}

	[Fact]
	public void Read_ExampleFile_OnlyNeedsAnEncryptionKey()
	{
		string example = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "config.example.yml"));

		Assert.EndsWith(": encryption_key has to be 32 bytes, Base64 encoded", ReadError(example));

		Read(example.Replace("<32 bytes, Base64 encoded>", "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8="));
	}

	private static AppConfig Read(string content)
	{
		using TestConfig file = new(content);

		return ConfigFile.Read(file.Path);
	}

	private static string ReadError(string content)
	{
		return Assert.Throws<ConfigException>(() => Read(content)).Message;
	}
}
