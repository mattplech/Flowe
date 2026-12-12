// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Common;

/// <summary>
/// How long deleted tasks, columns and tags stay in the project's trash before they are deleted
/// permanently (requirements §8.8). The trash view counts down to it, and the hourly purge applies
/// it (architecture: Soft delete, trash and archive).
/// </summary>
public static class TrashRetention
{
    public const int Days = 30;

    public static TimeSpan Period { get; } = TimeSpan.FromDays(Days);

    /// <summary>When an item deleted at <paramref name="deletedAt"/> is deleted permanently.</summary>
    public static DateTimeOffset PurgeAt(DateTimeOffset deletedAt) => deletedAt + Period;

    /// <summary>Items deleted before this time are due for permanent deletion at <paramref name="now"/>.</summary>
    public static DateTimeOffset Cutoff(DateTimeOffset now) => now - Period;
}
