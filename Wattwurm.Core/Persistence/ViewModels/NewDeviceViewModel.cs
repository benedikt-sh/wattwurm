namespace Wattwurm.Core.Persistence.ViewModels;

public record NewDeviceViewModel
{
	public required string MacAddress { get; init; }

	public string? IpAddress { get; init; }

	public required string Model { get; init; }

	public bool NeedsPassword { get; init; }
}
