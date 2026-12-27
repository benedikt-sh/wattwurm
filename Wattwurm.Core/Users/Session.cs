namespace Wattwurm.Core.Users;

// IsExtended is true if this use moved the expiry date, the cookie has to be sent again in this case.
public record Session(string UserName, UserRole UserRole, bool IsExtended);
