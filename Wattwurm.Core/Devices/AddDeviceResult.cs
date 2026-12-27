namespace Wattwurm.Core.Devices;

public enum AddDeviceResult
{
	Added,

	// It was added or ignored in the meantime
	NotNew,

	InvalidDetails,

	Unreachable,

	PasswordMissing,

	PasswordRejected
}
