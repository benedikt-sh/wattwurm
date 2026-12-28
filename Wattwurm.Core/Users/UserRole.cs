namespace Wattwurm.Core.Users;

// Stored in lower case in the database.
public enum UserRole
{
	// Can only read
	Viewer,

	// Can also control devices
	Operator,

	// Can do everything
	Admin
}
