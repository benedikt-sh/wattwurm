using System.Security.Claims;

namespace Wattwurm.Web;

/// <summary>
///		The values for the layout that all pages share.
/// </summary>
/// <param name="Title">The title of the page.</param>
/// <param name="User">The signed-in user. Pages without a user have no header.</param>
public record LayoutModel(string Title, ClaimsPrincipal? User);
