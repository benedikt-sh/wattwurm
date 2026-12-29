namespace Wattwurm.Core.Persistence.ViewModels;

/// <summary>
///		A device that was found, but neither added nor ignored yet.
/// </summary>
public record NewDeviceViewModel
{
	/// <summary>
	///		The MAC address, 12 hexadecimal digits in upper case without separators.
	/// </summary>
	public required string MacAddress { get; init; }

	/// <summary>
	///		The IP address, or <c>null</c> if the device has none.
	/// </summary>
	public string? IpAddress { get; init; }

	/// <summary>
	///		The name of the model.
	/// </summary>
	public required string Model { get; init; }

	/// <summary>
	///		Whether the device was protected with a password when it was found.
	/// </summary>
	public bool NeedsPassword { get; init; }
}
