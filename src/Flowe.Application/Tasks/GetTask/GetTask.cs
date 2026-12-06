// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tasks.GetTask;

/// <summary>A task with all its fields, as the task detail dialog shows it (requirements §8.3).</summary>
/// <param name="TaskKeyOrId">The task, by task key, such as <c>WEB-42</c>, or internal ID.</param>
public sealed record GetTask(string TaskKeyOrId) : IQuery<TaskDetail>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
