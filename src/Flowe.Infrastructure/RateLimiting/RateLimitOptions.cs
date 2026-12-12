// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.RateLimiting;

/// <summary>The per-user limits of the pipeline (architecture: Rate limiting), each changeable through its variable.</summary>
public sealed class RateLimitOptions
{
    /// <summary>How many commands a user may send at once before the steady rate applies.</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_WRITES_BURST")]
    [Range(1, 100_000)]
    public int WritesBurst { get; init; } = 120;

    [ConfigurationKeyName("FLOWE_RATE_LIMIT_WRITES_PER_SECOND")]
    [Range(0.01, 10_000)]
    public double WritesPerSecond { get; init; } = 3;

    /// <summary>Board loads per user and minute (architecture: Rate limiting).</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_BOARD_LOADS_PER_MINUTE")]
    [Range(1, 100_000)]
    public int BoardLoadsPerMinute { get; init; } = 60;

    /// <summary>Project key checks per user and minute (requirements §7.1).</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE")]
    [Range(1, 100_000)]
    public int ProjectKeyChecksPerMinute { get; init; } = 30;

    /// <summary>Project key checks per user and day, which keep anyone from listing every key in use.</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_DAY")]
    [Range(1, 10_000_000)]
    public int ProjectKeyChecksPerDay { get; init; } = 300;

    /// <summary>Invite links (and later tokens) a user may create per hour (architecture: Rate limiting).</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_CREDENTIAL_CREATIONS_PER_HOUR")]
    [Range(1, 100_000)]
    public int CredentialCreationsPerHour { get; init; } = 20;

    /// <summary>File uploads, such as avatars, per user and minute (architecture: Rate limiting).</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_UPLOADS_PER_MINUTE")]
    [Range(1, 100_000)]
    public int UploadsPerMinute { get; init; } = 30;

    /// <summary>Searches, such as for users to invite, per user and minute (architecture: Rate limiting).</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_SEARCHES_PER_MINUTE")]
    [Range(1, 100_000)]
    public int SearchesPerMinute { get; init; } = 60;

    /// <summary>Activity log and task history queries, per user and minute (architecture: Rate limiting).</summary>
    [ConfigurationKeyName("FLOWE_RATE_LIMIT_LOG_QUERIES_PER_MINUTE")]
    [Range(1, 100_000)]
    public int LogQueriesPerMinute { get; init; } = 60;
}
