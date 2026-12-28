namespace Wattwurm.Core.Persistence.ViewModels;

/// <summary>
///		What is needed to check the password of a user.
/// </summary>
public record UserCredentialsViewModel
{
	/// <summary>
	///		The id of the user.
	/// </summary>
	public int Id { get; init; }

	/// <summary>
	///		The hash of the password.
	/// </summary>
	public required string PasswordHash { get; init; }
}
