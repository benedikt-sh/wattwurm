namespace Wattwurm.Core.Configuration;

public class DatabaseConfig
{
	public required string Host { get; init; }

	public required int Port { get; init; }

	public required string Name { get; init; }

	public required string User { get; init; }

	public required string Password { get; init; }
}
