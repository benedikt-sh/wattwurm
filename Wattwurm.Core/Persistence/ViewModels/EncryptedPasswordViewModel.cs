namespace Wattwurm.Core.Persistence.ViewModels;

public record EncryptedPasswordViewModel
{
	public required string MacAddress { get; init; }

	public required byte[] EncryptedPassword { get; init; }
}
