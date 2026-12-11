// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks.CreateTask;

/// <summary>
/// Creates a task at the top of a column's manual order (requirements §8.3, §8.4). Only the title
/// is required. A task created in the done column is completed at once (requirements §8.2).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="Task">The new task.</param>
public sealed record CreateTask(string ProjectKeyOrId, NewTask Task) : ICommand<TaskDetail>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>A new task's column and fields; only the title is required.</summary>
/// <param name="ColumnId">The column the task is created in, at the top.</param>
/// <param name="Title">The task's title.</param>
/// <param name="Description">The description, as Markdown.</param>
/// <param name="Priority">The task's priority; Normal when left out.</param>
/// <param name="DueAt">When the task is due. Without an offset, the time is read in the user's time zone.</param>
/// <param name="Assignees">The members to assign at once, whose roles must be assignable (requirements §8.3).</param>
/// <param name="Tags">The project's tags to add at once (requirements §8.6).</param>
/// <remarks>The length attributes only publish the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record NewTask(
    Guid ColumnId,
    [property: Length(TaskTitle.MinLength, TaskTitle.MaxLength)] string Title,
    [property: MaxLength(TaskItem.DescriptionMaxLength)] string? Description,
    Priority? Priority,
    DateTimeOffset? DueAt,
    [property: MaxLength(TaskItem.MaxAssignees)] IReadOnlyList<Guid>? Assignees = null,
    [property: MaxLength(TaskItem.MaxTags)] IReadOnlyList<Guid>? Tags = null);
