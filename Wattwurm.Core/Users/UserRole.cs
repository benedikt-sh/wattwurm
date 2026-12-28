namespace Wattwurm.Core.Users;

/// <summary>
///		What a user is allowed to do. Stored in lower case in the database.
/// </summary>
public enum UserRole
{
	/// <summary>
	///		Can only read.
	/// </summary>
	Viewer,

	/// <summary>
	///		Can also control devices.
	/// </summary>
	Operator,

	/// <summary>
	///		Can do everything.
	/// </summary>
	Admin
}
