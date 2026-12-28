using System.IO;
using Wattwurm.Server;
using Xunit;

namespace Wattwurm.Tests;

public class ProgramTests
{
	[Fact]
	public void Main_MissingConfig_ReturnsError()
	{
		string path = Path.Combine(Path.GetTempPath(), "missing", "config.yml");

		int exitCode = Program.Main(["--config", path]);

		Assert.Equal(1, exitCode);
	}
}
