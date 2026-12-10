// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Flowe.Infrastructure.Work;

/// <summary>Caps on expensive work (architecture: Rate limiting, Expensive work), each changeable through its variable.</summary>
public sealed class WorkLimitOptions
{
    /// <summary>
    /// Password hashes computed at the same time; by default one per CPU core. Compose passes the
    /// variable empty when it isn't set, which means the default too.
    /// </summary>
    [ConfigurationKeyName("FLOWE_WORK_LIMIT_PASSWORD_HASHING")]
    [Range(1, 1_000)]
    public int? PasswordHashing { get; init; }

    /// <summary>Password hashes that may wait for a free slot before further ones are refused at once.</summary>
    [ConfigurationKeyName("FLOWE_WORK_QUEUE_PASSWORD_HASHING")]
    [Range(0, 10_000)]
    public int PasswordHashingQueue { get; init; } = 50;

    /// <summary>Images decoded and re-encoded at the same time; each may need about 250 MB (ADR 0019).</summary>
    [ConfigurationKeyName("FLOWE_WORK_LIMIT_IMAGE_PROCESSING")]
    [Range(1, 1_000)]
    public int ImageProcessing { get; init; } = 1;

    /// <summary>Images that may wait for a free slot before further ones are refused at once.</summary>
    [ConfigurationKeyName("FLOWE_WORK_QUEUE_IMAGE_PROCESSING")]
    [Range(0, 10_000)]
    public int ImageProcessingQueue { get; init; } = 10;
}
