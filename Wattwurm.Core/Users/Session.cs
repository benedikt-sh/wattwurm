namespace Wattwurm.Core.Users;

/// <summary>
///		A valid session.
/// </summary>
/// <param name="UserName">The name of the user.</param>
/// <param name="UserRole">The role of the user.</param>
/// <param name="IsExtended">Whether this use moved the expiry date, so that the cookie has to be sent again.</param>
public record Session(string UserName, UserRole UserRole, bool IsExtended);
