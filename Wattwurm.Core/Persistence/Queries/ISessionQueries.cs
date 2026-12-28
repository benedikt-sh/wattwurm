using System.Threading.Tasks;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Persistence.Queries;

/// <summary>
///		Provides read access to the stored sessions.
/// </summary>
public interface ISessionQueries
{
	/// <summary>
	///		Reads a session together with its user. Expired sessions are ignored.
	/// </summary>
	/// <returns>The matching <see cref="SessionViewModel"/>, or <c>null</c> if there is none.</returns>
	Task<SessionViewModel?> FindAsync(byte[] tokenHash);
}
