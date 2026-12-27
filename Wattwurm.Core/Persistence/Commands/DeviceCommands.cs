using System.Data;
using System.Threading.Tasks;
using Dapper;

namespace Wattwurm.Core.Persistence.Commands;

/// <inheritdoc />
public class DeviceCommands(IDbConnection dbConnection)
	: IDeviceCommands
{
	/// <inheritdoc />
	public async Task<int> SaveDiscoveredAsync(string macAddress, string? ipAddress, string model, bool needsPassword)
	{
		return await dbConnection.ExecuteAsync(
			"""
			INSERT INTO devices ("MacAddress", "IpAddress", "Model", "NeedsPassword")
			VALUES (@macAddress, @ipAddress, @model, @needsPassword)
			ON CONFLICT ("MacAddress") DO UPDATE
			SET "IpAddress" = excluded."IpAddress",
			    "Model" = excluded."Model",
			    "NeedsPassword" = excluded."NeedsPassword"
			""",
			new
			{
				macAddress,
				ipAddress,
				model,
				needsPassword
			}
		);
	}
}
