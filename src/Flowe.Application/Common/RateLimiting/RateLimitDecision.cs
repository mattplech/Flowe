// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.RateLimiting;

/// <summary>Whether a request may run now, and otherwise how long to wait.</summary>
public readonly record struct RateLimitDecision(bool IsAllowed, TimeSpan RetryAfter)
{
    public static RateLimitDecision Allowed { get; } = new(true, TimeSpan.Zero);

    public static RateLimitDecision Refused(TimeSpan retryAfter) => new(false, retryAfter);
}
