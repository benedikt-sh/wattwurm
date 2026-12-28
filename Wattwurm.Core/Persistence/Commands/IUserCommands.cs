using System.Threading.Tasks;
using Wattwurm.Core.Users;

namespace Wattwurm.Core.Persistence.Commands;

/// <summary>
///		Provides write access to the stored users.
/// </summary>
public interface IUserCommands
{
	/// <summary>
	///		Creates a new user, unless the name is already taken. Names are compared case-insensitively.
	/// </summary>
	/// <returns>The number of created users, 0 if the name is taken.</returns>
	Task<int> CreateAsync(string name, string passwordHash, UserRole role);
}
