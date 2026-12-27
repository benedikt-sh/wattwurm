using System;
using System.Collections.Generic;
using System.Net;

namespace Wattwurm.Core.Configuration;

public class DiscoveryConfig
{
	public required bool Mdns { get; init; }

	public required IReadOnlyList<IPNetwork> Subnets { get; init; }

	public required TimeSpan Interval { get; init; }
}
