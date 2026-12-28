namespace Wattwurm.Core.Users;

public enum CreateUserResult
{
	Created,

	NameMissing,

	NameTaken,

	PasswordTooShort
}
