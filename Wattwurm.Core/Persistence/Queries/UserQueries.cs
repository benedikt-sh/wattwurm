using System.Data;
using System.Threading.Tasks;
using Dapper;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Persistence.Queries;

/// <inheritdoc />
public class UserQueries(IDbConnection dbConnection)
	: IUserQueries
{
	/// <inheritdoc />
	public async Task<UserCredentialsViewModel?> FindCredentialsAsync(string name)
	{
		return await dbConnection.QuerySingleOrDefaultAsync<UserCredentialsViewModel>(
			"""SELECT "Id", "PasswordHash" FROM users WHERE lower("Name") = lower(@name)""",
			new
			{
				name
			}
		);
	}
}
