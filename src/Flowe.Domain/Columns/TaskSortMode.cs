// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Columns;

/// <summary>
/// How a user sees one column's tasks (requirements §8.4): a personal setting per user and column,
/// which follows the user across devices. The server always returns tasks in manual order; the
/// client sorts them, falling back to the manual order on ties.
/// </summary>
public enum TaskSortMode
{
    /// <summary>The manual order every member shares; the default.</summary>
    Manual,

    /// <summary>Title A–Z.</summary>
    TitleAscending,

    /// <summary>Title Z–A.</summary>
    TitleDescending,

    /// <summary>Newest first, by creation date.</summary>
    NewestFirst,

    /// <summary>Oldest first, by creation date.</summary>
    OldestFirst,

    /// <summary>Recently updated first.</summary>
    RecentlyUpdated,

    /// <summary>Due date, soonest first; tasks without a due date last.</summary>
    DueDate,

    /// <summary>Priority, Critical first.</summary>
    Priority,
}
