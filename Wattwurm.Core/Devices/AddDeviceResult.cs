namespace Wattwurm.Core.Devices;

/// <summary>
///		The result of adding a device.
/// </summary>
public enum AddDeviceResult
{
	/// <summary>
	///		The device was added.
	/// </summary>
	Added,

	/// <summary>
	///		The device was added or ignored in the meantime.
	/// </summary>
	NotNew,

	/// <summary>
	///		The name, icon or number is not valid.
	/// </summary>
	InvalidDetails,

	/// <summary>
	///		The device does not answer.
	/// </summary>
	Unreachable,

	/// <summary>
	///		The device needs a password, but none was entered.
	/// </summary>
	PasswordMissing,

	/// <summary>
	///		The device does not accept the password.
	/// </summary>
	PasswordRejected
}
