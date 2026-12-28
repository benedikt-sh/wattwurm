namespace Wattwurm.Web;

/// <summary>
///		The values for the sign-in page.
/// </summary>
/// <param name="Name">The name that was entered.</param>
/// <param name="HasFailed">Whether the name or the password was wrong.</param>
public record SignInModel(string? Name = null, bool HasFailed = false);
