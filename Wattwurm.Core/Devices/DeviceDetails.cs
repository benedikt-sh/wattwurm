namespace Wattwurm.Core.Devices;

/// <summary>
///		What the user decides about a device.
/// </summary>
/// <param name="Name">The name of the device.</param>
/// <param name="Icon">The name of the icon.</param>
/// <param name="Number">Tells apart devices with the same icon.</param>
public record DeviceDetails(string Name, string Icon, int? Number)
{
	/// <summary>
	///		The maximum number of characters in a name.
	/// </summary>
	public const int MaxNameLength = 40;

	/// <summary>
	///		The highest number, it still fits next to the icon.
	/// </summary>
	public const int MaxNumber = 99;

	/// <summary>
	///		Whether the name, icon and number can be stored.
	/// </summary>
	public bool IsValid => Name.Trim().Length is > 0 and <= MaxNameLength
		&& Icon.Length > 0
		&& Number is null or (>= 0 and <= MaxNumber);
}
