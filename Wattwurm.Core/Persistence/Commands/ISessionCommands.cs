using System;
using System.Threading.Tasks;

namespace Wattwurm.Core.Persistence.Commands;

/// <summary>
///		Provides write access to the stored sessions.
/// </summary>
public interface ISessionCommands
{
	/// <summary>
	///		Creates a new session.
	/// </summary>
	/// <returns>The number of affected rows.</returns>
	Task<int> CreateAsync(byte[] tokenHash, int userId, DateTime expiresAt);

	/// <summary>
	///		Moves the expiry date of a session.
	/// </summary>
	/// <returns>The number of affected rows.</returns>
	Task<int> ExtendAsync(byte[] tokenHash, DateTime expiresAt);

	/// <summary>
	///		Deletes a session.
	/// </summary>
	/// <returns>The number of deleted sessions.</returns>
	Task<int> DeleteAsync(byte[] tokenHash);

	/// <summary>
	///		Deletes all expired sessions.
	/// </summary>
	/// <returns>The number of deleted sessions.</returns>
	Task<int> DeleteExpiredAsync();
}
