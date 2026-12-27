using Wattwurm.Server;
using Xunit;

namespace Wattwurm.Tests;

public class CommandLineTests
{
	[Theory]
	[InlineData("", null, "config.yml")]
	[InlineData("--config other.yml", null, "other.yml")]
	[InlineData("--config=other.yml", null, "other.yml")]
	[InlineData("--environment Staging", null, "config.yml")]
	[InlineData("create-admin", "create-admin", "config.yml")]
	[InlineData("create-admin --config other.yml", "create-admin", "other.yml")]
	[InlineData("--config other.yml create-admin", "create-admin", "other.yml")]
	[InlineData("--config=other.yml create-admin", "create-admin", "other.yml")]
	public void Parse_ValidArguments_ReturnsCommandAndConfig(string arguments, string? command, string configPath)
	{
		Assert.Equal(new CommandLine(command, configPath), CommandLine.Parse(Split(arguments)));
	}

	[Theory]
	[InlineData("create-user", "Unknown argument create-user")]
	[InlineData("--config other.yml create-user", "Unknown argument create-user")]
	[InlineData("create-admin anna", "Unknown argument anna")]
	[InlineData("-c other.yml", "Unknown argument -c")]
	[InlineData("--confg other.yml", "Unknown option --confg")]
	[InlineData("create-admin --config", "--config needs a value")]
	[InlineData("--config=", "--config needs a value")]
	public void Parse_InvalidArguments_NamesTheProblem(string arguments, string problem)
	{
		CommandLineException exception = Assert.Throws<CommandLineException>(() => CommandLine.Parse(Split(arguments)));

		Assert.StartsWith($"{problem}. Usage:", exception.Message);
	}

	private static string[] Split(string arguments)
	{
		return arguments.Length == 0 ? [] : arguments.Split(' ');
	}
}
