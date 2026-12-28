using System;
using Wattwurm.Core.Users;

namespace Wattwurm.Core.Persistence.ViewModels;

/// <summary>
///		A session together with its user.
/// </summary>
public record SessionViewModel
{
	/// <summary>
	///		The name of the user.
	/// </summary>
	public required string UserName { get; init; }

	/// <summary>
	///		The role of the user.
	/// </summary>
	public UserRole UserRole { get; init; }

	/// <summary>
	///		When the session ends unless it is used again, in UTC.
	/// </summary>
	public DateTime ExpiresAt { get; init; }
}
