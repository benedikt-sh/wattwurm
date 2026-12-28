using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Wattwurm.Core.Persistence.Commands;

namespace Wattwurm.Core.Users;

/// <summary>
///		Manages the users of the app.
/// </summary>
public class UserService(IUserCommands userCommands, IPasswordHasher<string> passwordHasher)
{
	/// <summary>
	///		The minimum number of characters in a password.
	/// </summary>
	public const int MinimumPasswordLength = 12;

	/// <summary>
	///		Checks the name and the password and creates a user. Only the hash of the password is stored.
	/// </summary>
	public async Task<CreateUserResult> CreateAsync(string name, string password, UserRole role)
	{
		string trimmedName = name.Trim();
		if (trimmedName.Length == 0)
		{
			return CreateUserResult.NameMissing;
		}

		if (password.Length < MinimumPasswordLength)
		{
			return CreateUserResult.PasswordTooShort;
		}

		string passwordHash = passwordHasher.HashPassword(trimmedName, password);
		int    createdUsers = await userCommands.CreateAsync(trimmedName, passwordHash, role);

		return createdUsers == 1 ? CreateUserResult.Created : CreateUserResult.NameTaken;
	}
}
