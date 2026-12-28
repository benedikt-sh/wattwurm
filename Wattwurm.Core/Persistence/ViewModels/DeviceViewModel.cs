namespace Wattwurm.Core.Persistence.ViewModels;

/// <summary>
///		An added device.
/// </summary>
public record DeviceViewModel
{
	/// <summary>
	///		The name that the user has chosen.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	///		The name of the icon.
	/// </summary>
	public required string Icon { get; init; }

	/// <summary>
	///		The number next to the icon.
	/// </summary>
	public int? Number { get; init; }
}
