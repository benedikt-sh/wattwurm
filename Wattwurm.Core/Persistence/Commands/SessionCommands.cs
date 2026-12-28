using System;
using System.Data;
using System.Threading.Tasks;
using Dapper;

namespace Wattwurm.Core.Persistence.Commands;

/// <inheritdoc />
public class SessionCommands(IDbConnection dbConnection)
	: ISessionCommands
{
	/// <inheritdoc />
	public async Task<int> CreateAsync(byte[] tokenHash, int userId, DateTime expiresAt)
	{
		return await dbConnection.ExecuteAsync(
			"""
			INSERT INTO sessions ("TokenHash", "UserId", "ExpiresAt")
			VALUES (@tokenHash, @userId, @expiresAt)
			""",
			new
			{
				tokenHash,
				userId,
				expiresAt
			}
		);
	}

	/// <inheritdoc />
	public async Task<int> ExtendAsync(byte[] tokenHash, DateTime expiresAt)
	{
		return await dbConnection.ExecuteAsync(
			"""UPDATE sessions SET "ExpiresAt" = @expiresAt WHERE "TokenHash" = @tokenHash""",
			new
			{
				tokenHash,
				expiresAt
			}
		);
	}

	/// <inheritdoc />
	public async Task<int> DeleteAsync(byte[] tokenHash)
	{
		return await dbConnection.ExecuteAsync(
			"""DELETE FROM sessions WHERE "TokenHash" = @tokenHash""",
			new
			{
				tokenHash
			}
		);
	}

	/// <inheritdoc />
	public async Task<int> DeleteExcessAsync(int userId, int maxSessions)
	{
		// The expiry date moves with each use, so the lowest one belongs to the least recently used session.
		return await dbConnection.ExecuteAsync(
			"""
			DELETE FROM sessions
			WHERE "TokenHash" IN (
				SELECT "TokenHash"
				FROM sessions
				WHERE "UserId" = @userId
				ORDER BY "ExpiresAt" DESC, "CreatedAt" DESC
				OFFSET @maxSessions
			)
			""",
			new
			{
				userId,
				maxSessions
			}
		);
	}

	/// <inheritdoc />
	public async Task<int> DeleteExpiredAsync()
	{
		return await dbConnection.ExecuteAsync("""DELETE FROM sessions WHERE "ExpiresAt" <= now()""");
	}
}
