namespace Wattwurm.Core.Persistence.ViewModels;

/// <summary>
///		The encrypted password of a device.
/// </summary>
public record EncryptedPasswordViewModel
{
	/// <summary>
	///		The MAC address, 12 hexadecimal digits in upper case without separators.
	/// </summary>
	public required string MacAddress { get; init; }

	/// <summary>
	///		The value created by <c>DevicePasswordCipher</c>.
	/// </summary>
	public required byte[] EncryptedPassword { get; init; }
}
