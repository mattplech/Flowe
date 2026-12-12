// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.RateLimiting;

/// <summary>
/// The per-user limits of the pipeline, counted across all channels (architecture: Rate limiting).
/// The other classes of that table (board loads, searches, log queries, …) join with their operations.
/// </summary>
public enum RateLimitClass
{
    /// <summary>Every command of a signed-in user: a burst allowance that refills steadily.</summary>
    Writes,

    /// <summary>Opening a board, which loads every task summary of a project (requirements §14.3).</summary>
    BoardLoads,

    /// <summary>Project key availability checks, so they can't list every key in use (requirements §7.1).</summary>
    ProjectKeyChecksPerMinute,

    /// <summary>The daily allowance of the same checks.</summary>
    ProjectKeyChecksPerDay,

    /// <summary>Creating invite links, and later tokens: each makes a credential that outlives the session (requirements §14.3).</summary>
    CredentialCreations,

    /// <summary>File uploads, such as avatars, whose processing is expensive (architecture: Rate limiting).</summary>
    Uploads,

    /// <summary>Searches, such as for users to invite; later also task searches, My tasks and full task lists.</summary>
    Searches,

    /// <summary>Reading the activity log and task history; later also the audit log (architecture: Rate limiting).</summary>
    LogQueries,
}
