// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tasks.AddTaskTag;

/// <summary>
/// Adds one of the project's tags to a task (requirements §8.6). Adding a tag the task already has
/// changes nothing.
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key, such as <c>WEB-42</c>, or internal ID.</param>
/// <param name="TagId">The tag to add, which must belong to the task's project.</param>
public sealed record AddTaskTag(string TaskKeyOrId, Guid TagId) : ICommand<TaskDetail>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
