using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Persistence.Queries;

/// <inheritdoc />
public class DeviceQueries(IDbConnection dbConnection)
	: IDeviceQueries
{
	/// <inheritdoc />
	public async Task<List<EncryptedPasswordViewModel>> ReadEncryptedPasswordsAsync()
	{
		return (await dbConnection.QueryAsync<EncryptedPasswordViewModel>(
			"""
			SELECT "MacAddress", "EncryptedPassword"
			FROM devices
			WHERE "EncryptedPassword" IS NOT NULL
			"""
		)).ToList();
	}

	/// <inheritdoc />
	public async Task<List<NewDeviceViewModel>> ReadNewAsync()
	{
		return (await dbConnection.QueryAsync<NewDeviceViewModel>(
			"""
			SELECT "MacAddress", "IpAddress", "Model", "NeedsPassword"
			FROM devices
			WHERE "Status" = 'new' AND "IpAddress" IS NOT NULL
			ORDER BY "Id"
			"""
		)).ToList();
	}

	/// <inheritdoc />
	public async Task<NewDeviceViewModel?> FindNewAsync(string macAddress)
	{
		return await dbConnection.QuerySingleOrDefaultAsync<NewDeviceViewModel>(
			"""
			SELECT "MacAddress", "IpAddress", "Model", "NeedsPassword"
			FROM devices
			WHERE "MacAddress" = @macAddress AND "Status" = 'new'
			""",
			new
			{
				macAddress
			}
		);
	}

	/// <inheritdoc />
	public async Task<List<DeviceViewModel>> ReadAddedAsync()
	{
		return (await dbConnection.QueryAsync<DeviceViewModel>(
			"""
			SELECT "Name", "Icon", "Number"
			FROM devices
			WHERE "Status" = 'added'
			ORDER BY lower("Name"), "Number"
			"""
		)).ToList();
	}
}
