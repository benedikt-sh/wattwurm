using System.Net;

namespace Wattwurm.Core.Configuration;

public class AppConfig
{
	public required IPEndPoint ListenAddress { get; init; }

	public required byte[] EncryptionKey { get; init; }

	public required int MaxSessionsPerUser { get; init; }

	public required DatabaseConfig Database { get; init; }

	public required DiscoveryConfig Discovery { get; init; }
}
