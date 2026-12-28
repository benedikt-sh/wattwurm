using System;
using System.Collections.Generic;
using System.Net;

namespace Wattwurm.Core.Configuration;

/// <summary>
///		How new devices are found.
/// </summary>
public class DiscoveryConfig
{
	/// <summary>
	///		Whether to search with mDNS.
	/// </summary>
	public required bool Mdns { get; init; }

	/// <summary>
	///		The subnets to scan in addition to mDNS, empty for none.
	/// </summary>
	public required IReadOnlyList<IPNetwork> Subnets { get; init; }

	/// <summary>
	///		The time between two searches.
	/// </summary>
	public required TimeSpan Interval { get; init; }
}
