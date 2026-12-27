using System.Security.Claims;

namespace Wattwurm.Web;

// Pages without a user have no header.
public record LayoutModel(string Title, ClaimsPrincipal? User);
