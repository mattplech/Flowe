// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tasks.AddTaskAssignee;

/// <summary>
/// Assigns a member of the task's project whose role can be assigned (requirements §8.3). Assigning
/// someone already assigned changes nothing.
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key, such as <c>WEB-42</c>, or internal ID.</param>
/// <param name="UserId">The member to assign.</param>
public sealed record AddTaskAssignee(string TaskKeyOrId, Guid UserId) : ICommand<TaskDetail>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
