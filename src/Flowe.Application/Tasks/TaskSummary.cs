// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Tags;

namespace Flowe.Application.Tasks;

/// <summary>
/// The lightweight form of a task that the board loads for every task (requirements §14.5). The
/// checklist and attachment counts join it with the steps that bring them.
/// </summary>
/// <param name="Id">The task's internal ID.</param>
/// <param name="Key">The task key, such as <c>WEB-42</c>.</param>
/// <param name="ColumnId">The column the task is in.</param>
/// <param name="OrderKey">The task's place in its column's manual order: tasks sort by it, compared byte by byte (ADR 0008).</param>
/// <param name="Title">The task's title.</param>
/// <param name="DescriptionPreview">The start of the description as plain text, cut at a word boundary; empty without a description.</param>
/// <param name="Priority">The task's priority.</param>
/// <param name="DueAt">When the task is due, if it has a due date.</param>
/// <param name="CreatedAt">When the task was created.</param>
/// <param name="UpdatedAt">When the task last changed; reordering within its column doesn't count.</param>
/// <param name="CompletedAt">When the task moved into the done column, while it is there.</param>
/// <param name="Assignees">The IDs of the assigned members, in the order they were assigned; the board lists the members.</param>
/// <param name="Tags">The IDs of the task's tags outside the trash, in the order they were added; the board lists the tags.</param>
/// <param name="Revision">Increases with every change, moves included.</param>
public sealed record TaskSummary(
    Guid Id,
    string Key,
    Guid ColumnId,
    string OrderKey,
    string Title,
    string DescriptionPreview,
    Priority Priority,
    DateTimeOffset? DueAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<Guid> Assignees,
    IReadOnlyList<Guid> Tags,
    long Revision);

/// <summary>A task with everything the task detail dialog shows (requirements §8.3).</summary>
/// <param name="Id">The task's internal ID.</param>
/// <param name="Key">The task key, such as <c>WEB-42</c>.</param>
/// <param name="ColumnId">The column the task is in.</param>
/// <param name="OrderKey">The task's place in its column's manual order (ADR 0008).</param>
/// <param name="Title">The task's title.</param>
/// <param name="Description">The description, as Markdown; empty when it has none.</param>
/// <param name="DescriptionPreview">The start of the description as plain text, as the task's card shows it.</param>
/// <param name="Priority">The task's priority.</param>
/// <param name="DueAt">When the task is due, if it has a due date.</param>
/// <param name="CreatedAt">When the task was created.</param>
/// <param name="CreatedBy">Who created the task.</param>
/// <param name="UpdatedAt">When the task last changed; reordering within its column doesn't count.</param>
/// <param name="CompletedAt">When the task moved into the done column, while it is there.</param>
/// <param name="Assignees">The assigned members, in the order they were assigned.</param>
/// <param name="Tags">The task's tags outside the trash, in the order they were added.</param>
/// <param name="Version">Increases with every edit of the title, description, priority or due date; sent back with edits (requirements §9.1).</param>
/// <param name="Revision">Increases with every change, moves included.</param>
public sealed record TaskDetail(
    Guid Id,
    string Key,
    Guid ColumnId,
    string OrderKey,
    string Title,
    string Description,
    string DescriptionPreview,
    Priority Priority,
    DateTimeOffset? DueAt,
    DateTimeOffset CreatedAt,
    UserSummary CreatedBy,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<Person> Assignees,
    IReadOnlyList<TagSummary> Tags,
    int Version,
    long Revision);
