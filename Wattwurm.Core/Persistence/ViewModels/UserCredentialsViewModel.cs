namespace Wattwurm.Core.Persistence.ViewModels;

public record UserCredentialsViewModel
{
	public int Id { get; init; }

	public required string PasswordHash { get; init; }
}
