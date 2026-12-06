// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks.UpdateTask;

/// <summary>
/// Edits a task's title, description, priority and due date (requirements §8.3). With a version, a
/// task changed by someone else since is refused with <c>concurrency.conflict</c>, which carries the
/// task as it is now (requirements §9.1).
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key or internal ID.</param>
/// <param name="Changes">What changes; a field left out stays as it is.</param>
public sealed record UpdateTask(string TaskKeyOrId, TaskChanges Changes) : ICommand<TaskDetail>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}

/// <summary>A task's new fields; a field left out stays as it is.</summary>
/// <param name="Title">The new title.</param>
/// <param name="Description">The new description, as Markdown; empty clears it.</param>
/// <param name="Priority">The new priority.</param>
/// <param name="DueAt">The new due date, or <c>null</c> to clear it. Without an offset, the time is read in the user's time zone.</param>
/// <param name="Version">The task's version the edit was made on, for conflict detection (requirements §9.1).</param>
/// <remarks>The length attributes only publish the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record TaskChanges(
    [property: Length(TaskTitle.MinLength, TaskTitle.MaxLength)] string? Title,
    [property: MaxLength(TaskItem.DescriptionMaxLength)] string? Description,
    Priority? Priority,
    PatchValue<DateTimeOffset?> DueAt,
    int? Version);
