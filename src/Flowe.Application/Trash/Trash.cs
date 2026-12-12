// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Trash;

/// <summary>
/// A project's trash as its trash view shows it (requirements §8.8): the columns that are in the
/// trash or hold tasks that are, in board order, and the tags in the trash. It holds only what the
/// user may see there. Like the board, it isn't paginated: the task limit and the 30-day purge keep
/// it bounded (requirements §11).
/// </summary>
/// <param name="Columns">
/// In board order: the columns in the trash, with every task in them (with ManageColumns), and the
/// columns on the board that hold tasks in the trash (with DeleteTask). A column without tasks the
/// user may see is left out, unless it is itself in the trash.
/// </param>
/// <param name="Tags">The tags in the trash, in the order they were created (with ManageTags).</param>
public sealed record TrashContents(IReadOnlyList<TrashColumn> Columns, IReadOnlyList<TrashTag> Tags);

/// <summary>A column of the trash view: one in the trash, or one on the board as the container of its tasks in the trash.</summary>
/// <param name="Id">The column's internal ID.</param>
/// <param name="Name">The column's name.</param>
/// <param name="Color">The column's color.</param>
/// <param name="IsDone">Whether this is the project's done column.</param>
/// <param name="Deleted">How the column went to the trash; none for a column on the board.</param>
/// <param name="Tasks">Its tasks in the trash in manual order; for a column in the trash, every task in it.</param>
public sealed record TrashColumn(Guid Id, string Name, Color Color, bool IsDone, Deletion? Deleted, IReadOnlyList<TrashTask> Tasks);

/// <summary>A task in the trash, as its card in the trash view shows it.</summary>
/// <param name="Id">The task's internal ID.</param>
/// <param name="Key">The task key, such as <c>WEB-42</c>.</param>
/// <param name="ColumnId">The column it belongs to.</param>
/// <param name="Title">The task's title.</param>
/// <param name="DescriptionPreview">The start of the description as plain text; empty without a description.</param>
/// <param name="Priority">The task's priority.</param>
/// <param name="DueAt">When the task is due, if it has a due date.</param>
/// <param name="UpdatedAt">When the task last changed.</param>
/// <param name="CompletedAt">When the task moved into the done column, while it is there.</param>
/// <param name="Assignees">The IDs of the assigned members; the board lists the members.</param>
/// <param name="Tags">Its tags in the order they were added, those in the trash included and marked.</param>
/// <param name="Deleted">
/// How the task went to the trash: its own deletion when it was deleted on its own, otherwise its
/// column's (requirements §8.8).
/// </param>
/// <param name="DeletedWithColumn">Whether it went to the trash only with its column, without a deletion of its own.</param>
public sealed record TrashTask(
    Guid Id,
    string Key,
    Guid ColumnId,
    string Title,
    string DescriptionPreview,
    Priority Priority,
    DateTimeOffset? DueAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<Guid> Assignees,
    IReadOnlyList<TrashTaskTag> Tags,
    Deletion Deleted,
    bool DeletedWithColumn);

/// <summary>A tag on a task in the trash; one that is itself in the trash shows struck through (requirements §8.8).</summary>
/// <param name="Id">The tag's internal ID.</param>
/// <param name="Name">The tag's name.</param>
/// <param name="Color">The color of its chip.</param>
/// <param name="InTrash">Whether the tag is in the trash.</param>
public sealed record TrashTaskTag(Guid Id, string Name, Color Color, bool InTrash);

/// <summary>A tag in the trash.</summary>
/// <param name="Id">The tag's internal ID.</param>
/// <param name="Name">The tag's name.</param>
/// <param name="Color">The color of its chip.</param>
/// <param name="Deleted">How the tag went to the trash.</param>
/// <param name="TaskCount">How many tasks carry it, those in the trash included; they get it back when it is restored.</param>
public sealed record TrashTag(Guid Id, string Name, Color Color, Deletion Deleted, int TaskCount);

/// <summary>Who moved an item to the trash, when, and when the trash deletes it permanently (requirements §8.8).</summary>
/// <param name="By">Who deleted it.</param>
/// <param name="At">When it was deleted.</param>
/// <param name="PurgeAt">When it is deleted permanently, 30 days later.</param>
public sealed record Deletion(Person By, DateTimeOffset At, DateTimeOffset PurgeAt);
