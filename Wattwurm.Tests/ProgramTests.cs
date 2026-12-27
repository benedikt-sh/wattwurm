using System.IO;
using System.Threading.Tasks;
using Wattwurm.Server;
using Xunit;

namespace Wattwurm.Tests;

public class ProgramTests
{
	[Fact]
	public async Task Main_MissingConfig_ReturnsError()
	{
		string path = Path.Combine(Path.GetTempPath(), "missing", "config.yml");

		int exitCode = await Program.Main(["--config", path]);

		Assert.Equal(1, exitCode);
	}

	[Fact]
	public async Task Main_UnreachableDatabase_ReturnsError()
	{
		using TestConfig config = new(TestConfig.Content.Replace("port: 5432", "port: 1"));

		int exitCode = await Program.Main(["--config", config.Path]);

		Assert.Equal(1, exitCode);
	}

	[Fact]
	public async Task Main_UnknownCommand_ReturnsError()
	{
		int exitCode = await Program.Main(["create-user"]);

		Assert.Equal(1, exitCode);
	}
}
