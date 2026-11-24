// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Common.Pipeline;

/// <summary>
/// Per-user limits count across every channel, so switching channels never resets them
/// (requirements §14.3). Anonymous requests are limited per IP address by the HTTP layer instead,
/// and the System actor isn't limited.
/// </summary>
internal static class RequestRateLimits
{
    public static Error? Check(IRateLimiter limiter, Actor? actor, params ReadOnlySpan<RateLimitClass?> limits)
    {
        if (actor is not { UserId: { } userId })
        {
            return null;
        }

        var key = userId.ToString("N", CultureInfo.InvariantCulture);
        foreach (var limit in limits)
        {
            if (limit is { } rateLimit && limiter.TryAcquire(rateLimit, key) is { IsAllowed: false } decision)
            {
                return Errors.RateLimited(decision.RetryAfter);
            }
        }

        return null;
    }
}
