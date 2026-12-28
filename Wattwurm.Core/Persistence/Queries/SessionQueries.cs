using System.Data;
using System.Threading.Tasks;
using Dapper;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Persistence.Queries;

/// <inheritdoc />
public class SessionQueries(IDbConnection dbConnection)
	: ISessionQueries
{
	/// <inheritdoc />
	public async Task<SessionViewModel?> FindAsync(byte[] tokenHash)
	{
		return await dbConnection.QuerySingleOrDefaultAsync<SessionViewModel>(
			"""
			SELECT u."Name" AS "UserName",
			       u."Role" AS "UserRole",
			       s."ExpiresAt"
			FROM sessions s
			JOIN users u ON u."Id" = s."UserId"
			WHERE s."TokenHash" = @tokenHash AND s."ExpiresAt" > now()
			""",
			new
			{
				tokenHash
			}
		);
	}
}
