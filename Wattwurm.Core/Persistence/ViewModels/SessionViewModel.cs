using System;
using Wattwurm.Core.Users;

namespace Wattwurm.Core.Persistence.ViewModels;

public record SessionViewModel
{
	public required string UserName { get; init; }

	public UserRole UserRole { get; init; }

	public DateTime ExpiresAt { get; init; }
}
