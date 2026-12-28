using System;
using System.Threading.Tasks;
using Wattwurm.Core.Users;

namespace Wattwurm.Server.Commands;

/// <summary>
///		Asks for a name and a password and creates an admin.
/// </summary>
public class CreateAdminCommand(UserService users, IPrompt prompt)
	: ICliCommand
{
	/// <inheritdoc />
	public async Task<int> RunAsync()
	{
		string name     = prompt.AskText("Name");
		string password = prompt.AskSecret($"Password (at least {UserService.MinimumPasswordLength} characters)");
		if (password != prompt.AskSecret("Repeat password"))
		{
			return await FailAsync("The passwords do not match");
		}

		switch (await users.CreateAsync(name, password, UserRole.Admin))
		{
			case CreateUserResult.Created:
				Console.WriteLine($"Created admin {name.Trim()}");

				return 0;
			case CreateUserResult.NameMissing:
				return await FailAsync("The name is missing");
			case CreateUserResult.NameTaken:
				return await FailAsync($"The name {name.Trim()} is already taken");
			case CreateUserResult.PasswordTooShort:
				return await FailAsync(
					$"The password has to have at least {UserService.MinimumPasswordLength} characters");
			default:
				throw new InvalidOperationException("Unknown result");
		}
	}

	/// <summary>
	///		Writes the message to the error output.
	/// </summary>
	/// <returns>The exit code for a failure.</returns>
	private static async Task<int> FailAsync(string message)
	{
		await Console.Error.WriteLineAsync(message);

		return 1;
	}
}
