using Npgsql;
using Wattwurm.Core.Configuration;

namespace Wattwurm.Core.Persistence;

/// <summary>
///		Creates the connection to Postgres.
/// </summary>
public static class PostgresConnection
{
	/// <summary>
	///		Creates the connection pool. TLS is used if the server offers it.
	/// </summary>
	public static NpgsqlDataSource CreateDataSource(DatabaseConfig config)
	{
		NpgsqlConnectionStringBuilder connectionString = new()
		{
			ApplicationName = "wattwurm",
			Host            = config.Host,
			Port            = config.Port,
			Database        = config.Name,
			Username        = config.User,
			Password        = config.Password
		};

		// The slim builder keeps the native binary small, but leaves out TLS.
		NpgsqlSlimDataSourceBuilder builder = new(connectionString.ConnectionString);
		builder.EnableTransportSecurity();

		return builder.Build();
	}
}
