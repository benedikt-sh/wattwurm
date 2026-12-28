using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Wattwurm.Core.Persistence.Commands;
using Wattwurm.Core.Persistence.Queries;
using Wattwurm.Core.Persistence.ViewModels;

namespace Wattwurm.Core.Users;

/// <summary>
///		Manages the users of the app.
/// </summary>
public class UserService(
	IUserQueries userQueries,
	IUserCommands userCommands,
	IPasswordHasher<string> passwordHasher)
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

	/// <summary>
	///		Checks the name and the password of a user.
	/// </summary>
	/// <returns>The id of the user, or <c>null</c> for an unknown name and for a wrong password.</returns>
	public async Task<int?> CheckPasswordAsync(string name, string password)
	{
		UserCredentialsViewModel? user = await userQueries.FindCredentialsAsync(name.Trim());
		if (user is null)
		{
			// Takes as long as checking a password, so that the response time does not reveal which names exist.
			passwordHasher.HashPassword(name, password);

			return null;
		}

		PasswordVerificationResult result = passwordHasher.VerifyHashedPassword(name, user.PasswordHash, password);

		return result == PasswordVerificationResult.Failed ? null : user.Id;
	}
}
