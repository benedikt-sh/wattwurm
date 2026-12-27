namespace Wattwurm.Core.Persistence.ViewModels;

public record DeviceViewModel
{
	public required string Name { get; init; }

	public required string Icon { get; init; }

	public int? Number { get; init; }
}
