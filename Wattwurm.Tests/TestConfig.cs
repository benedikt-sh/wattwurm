using System;
using System.IO;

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

	public void Dispose()
	{
		File.Delete(Path);
	}
}
