using System;
using System.IO;
using Wattwurm.Core.Configuration;

namespace Wattwurm.Tests;

public sealed class TestConfig
	: IDisposable
{
	public const string Content =
		"""
		listen_address: 127.0.0.1:5000
		encryption_key: AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=
		database:
		  host: localhost
		  port: 5432
		  name: wattwurm
		  user: wattwurm
		  password: secret
		discovery:
		  mdns: true
		  subnets:
		    - 192.168.1.0/24
		    - 10.0.0.0/16
		  interval_minutes: 5
		""";

	public TestConfig(string content = Content)
	{
		File.WriteAllText(Path, content);
	}

	public string Path { get; } = System.IO.Path.GetTempFileName();

	public static string CreateContent(DatabaseConfig database)
	{
		return Content
			.Replace("host: localhost", $"host: {database.Host}")
			.Replace("port: 5432", $"port: {database.Port}")
			.Replace("name: wattwurm", $"name: {database.Name}")
			.Replace("user: wattwurm", $"user: {database.User}")
			.Replace("password: secret", $"password: {database.Password}");
	}

	public void Dispose()
	{
		File.Delete(Path);
	}
}
