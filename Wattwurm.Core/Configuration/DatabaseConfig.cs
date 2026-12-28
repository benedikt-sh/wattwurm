namespace Wattwurm.Core.Configuration;

/// <summary>
///		The connection to Postgres.
/// </summary>
public class DatabaseConfig
{
	/// <summary>
	///		The host name or IP address of the server.
	/// </summary>
	public required string Host { get; init; }

	/// <summary>
	///		The port of the server.
	/// </summary>
	public required int Port { get; init; }

	/// <summary>
	///		The name of the database.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	///		The user to connect with.
	/// </summary>
	public required string User { get; init; }

	/// <summary>
	///		The password of the user.
	/// </summary>
	public required string Password { get; init; }
}
