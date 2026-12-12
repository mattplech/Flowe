// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.RateLimiting;
using Microsoft.Extensions.Options;

namespace Flowe.Infrastructure.RateLimiting;

/// <summary>
/// Token buckets in memory, one per limit and key: there is one app instance, and counters may
/// reset when it restarts (ADR 0018). Time comes from <see cref="TimeProvider"/>, so tests can
/// fast-forward it.
/// </summary>
internal sealed class InMemoryRateLimiter(IOptions<RateLimitOptions> options, TimeProvider timeProvider) : IRateLimiter
{
    /// <summary>Above this many keys, buckets that have filled up again are forgotten: they hold no information.</summary>
    private const int CompactAbove = 10_000;

    private readonly Lock _lock = new();
    private readonly Dictionary<(RateLimitClass Limit, string Key), Bucket> _buckets = [];

    public RateLimitDecision TryAcquire(RateLimitClass limit, string key)
    {
        var (capacity, perSecond) = Settings(limit);
        var now = timeProvider.GetUtcNow();

        lock (_lock)
        {
            if (!_buckets.TryGetValue((limit, key), out var bucket))
            {
                if (_buckets.Count >= CompactAbove)
                {
                    Compact(now);
                }

                bucket = new Bucket(capacity, now);
                _buckets.Add((limit, key), bucket);
            }

            bucket.Refill(now, capacity, perSecond);
            if (bucket.Tokens >= 1)
            {
                bucket.Tokens--;
                return RateLimitDecision.Allowed;
            }

            return RateLimitDecision.Refused(TimeSpan.FromSeconds(Math.Ceiling((1 - bucket.Tokens) / perSecond)));
        }
    }

    private (double Capacity, double PerSecond) Settings(RateLimitClass limit) => limit switch
    {
        RateLimitClass.Writes => (options.Value.WritesBurst, options.Value.WritesPerSecond),

        // A window's allowance at once, refilled steadily over the window.
        RateLimitClass.BoardLoads => (options.Value.BoardLoadsPerMinute, options.Value.BoardLoadsPerMinute / 60.0),
        RateLimitClass.ProjectKeyChecksPerMinute =>
            (options.Value.ProjectKeyChecksPerMinute, options.Value.ProjectKeyChecksPerMinute / 60.0),
        RateLimitClass.ProjectKeyChecksPerDay =>
            (options.Value.ProjectKeyChecksPerDay, options.Value.ProjectKeyChecksPerDay / 86_400.0),
        RateLimitClass.CredentialCreations =>
            (options.Value.CredentialCreationsPerHour, options.Value.CredentialCreationsPerHour / 3_600.0),
        RateLimitClass.Uploads => (options.Value.UploadsPerMinute, options.Value.UploadsPerMinute / 60.0),
        RateLimitClass.Searches => (options.Value.SearchesPerMinute, options.Value.SearchesPerMinute / 60.0),
        RateLimitClass.LogQueries => (options.Value.LogQueriesPerMinute, options.Value.LogQueriesPerMinute / 60.0),
        _ => throw new ArgumentOutOfRangeException(nameof(limit), limit, "Not a rate limit."),
    };

    private void Compact(DateTimeOffset now)
    {
        foreach (var (entry, bucket) in _buckets.ToArray())
        {
            var (capacity, perSecond) = Settings(entry.Limit);
            bucket.Refill(now, capacity, perSecond);
            if (bucket.Tokens >= capacity)
            {
                _buckets.Remove(entry);
            }
        }
    }

    private sealed class Bucket(double tokens, DateTimeOffset updatedAt)
    {
        public double Tokens { get; set; } = tokens;

        public void Refill(DateTimeOffset now, double capacity, double perSecond)
        {
            var elapsed = Math.Max(0, (now - updatedAt).TotalSeconds);
            Tokens = Math.Min(capacity, Tokens + (elapsed * perSecond));
            updatedAt = now;
        }
    }
}
