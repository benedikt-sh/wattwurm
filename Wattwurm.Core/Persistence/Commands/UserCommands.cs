using System.Data;
using System.Threading.Tasks;
using Dapper;
using Wattwurm.Core.Users;

namespace Wattwurm.Core.Persistence.Commands;

/// <inheritdoc />
public class UserCommands(IDbConnection dbConnection)
	: IUserCommands
{
	/// <inheritdoc />
	public async Task<int> CreateAsync(string name, string passwordHash, UserRole role)
	{
		return await dbConnection.ExecuteAsync(
			"""
			INSERT INTO users ("Name", "PasswordHash", "Role")
			VALUES (@name, @passwordHash, @role)
			ON CONFLICT (lower("Name")) DO NOTHING
			""",
			new
			{
				name,
				passwordHash,
				role = role.ToString().ToLowerInvariant()
			}
		);
	}
}
