namespace Wattwurm.Core.Users;

/// <summary>
///		The result of creating a user.
/// </summary>
public enum CreateUserResult
{
	/// <summary>
	///		The user was created.
	/// </summary>
	Created,

	/// <summary>
	///		The name is empty.
	/// </summary>
	NameMissing,

	/// <summary>
	///		Another user already has the name.
	/// </summary>
	NameTaken,

	/// <summary>
	///		The password is shorter than <see cref="UserService.MinimumPasswordLength"/>.
	/// </summary>
	PasswordTooShort
}
