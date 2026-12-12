// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// How a user sees one column's tasks (requirements §8.4), as requests and results name it. It
/// mirrors Domain's sort modes, which presentation code can't see (ADR 0001).
/// </summary>
public enum SortMode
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

/// <summary>Converts between the contract's sort modes and Domain's, which have the same members.</summary>
public static class SortModeMapping
{
    public static TaskSortMode ToDomain(this SortMode mode) => Enum.Parse<TaskSortMode>(mode.ToString());

    public static SortMode ToContract(this TaskSortMode mode) => Enum.Parse<SortMode>(mode.ToString());
}
