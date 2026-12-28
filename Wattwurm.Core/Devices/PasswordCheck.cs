namespace Wattwurm.Core.Devices;

/// <summary>
///		The result of checking a password against a device.
/// </summary>
public enum PasswordCheck
{
	/// <summary>
	///		The device accepts the password.
	/// </summary>
	Accepted,

	/// <summary>
	///		The device has no password.
	/// </summary>
	NotNeeded,

	/// <summary>
	///		The device needs a password, but none was given.
	/// </summary>
	Missing,

	/// <summary>
	///		The device does not accept the password.
	/// </summary>
	Rejected,

	/// <summary>
	///		The device does not answer, or another one uses its address by now.
	/// </summary>
	Unreachable
}
