// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Api.Http;

/// <summary>Architecture: Rate limiting, "Anonymous auth endpoints".</summary>
public sealed class AnonymousRateLimitOptions
{
    /// <summary>Requests per minute and IP address to the endpoints that need no sign-in.</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE")]
    [Range(1, 100_000)]
    public int PerMinute { get; init; } = 10;
}
