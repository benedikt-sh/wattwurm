using System.Net;

namespace Wattwurm.Core.Configuration;

/// <summary>
///		The settings from <c>config.yml</c>.
/// </summary>
public class AppConfig
{
	/// <summary>
	///		The IP address and port of the web interface.
	/// </summary>
	public required IPEndPoint ListenAddress { get; init; }

	/// <summary>
	///		The key that encrypts the device passwords in the database.
	/// </summary>
	public required byte[] EncryptionKey { get; init; }

	/// <summary>
	///		How many sessions a user can have at the same time.
	/// </summary>
	public required int MaxSessionsPerUser { get; init; }

	/// <summary>
	///		The connection to Postgres.
	/// </summary>
	public required DatabaseConfig Database { get; init; }

	/// <summary>
	///		How new devices are found.
	/// </summary>
	public required DiscoveryConfig Discovery { get; init; }
}
