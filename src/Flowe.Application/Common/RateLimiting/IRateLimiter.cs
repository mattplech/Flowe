// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.RateLimiting;

/// <summary>
/// Counts requests per key, such as a user's ID, in memory: there is one app instance (ADR 0018).
/// An allowed request is counted; a refused one isn't.
/// </summary>
public interface IRateLimiter
{
    RateLimitDecision TryAcquire(RateLimitClass limit, string key);
}
