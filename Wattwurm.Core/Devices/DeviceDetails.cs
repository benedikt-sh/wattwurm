namespace Wattwurm.Core.Devices;

// What the user decides about a device. The number tells apart devices with the same icon.
public record DeviceDetails(string Name, string Icon, int? Number)
{
	public const int MaxNameLength = 40;

	public const int MaxNumber = 99;

	public bool IsValid => Name.Trim().Length is > 0 and <= MaxNameLength
		&& Icon.Length > 0
		&& Number is null or (>= 0 and <= MaxNumber);
}
