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
}
