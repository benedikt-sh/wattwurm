using System.Threading.Tasks;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Persistence.Queries;

/// <summary>
///		Provides read access to the stored users.
/// </summary>
public interface IUserQueries
{
	/// <summary>
	///		Reads what is needed to check a password. Names are compared case-insensitively.
	/// </summary>
	/// <returns>The matching <see cref="UserCredentialsViewModel"/>, or <c>null</c> if there is none.</returns>
	Task<UserCredentialsViewModel?> FindCredentialsAsync(string name);
}
