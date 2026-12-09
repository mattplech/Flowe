// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tasks.RemoveTaskAssignee;

/// <summary>
/// Unassigns someone from a task (requirements §8.3). Someone who isn't assigned changes nothing.
/// The web app sends it only when the Undo popup has run out (ADR 0041).
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key, such as <c>WEB-42</c>, or internal ID.</param>
/// <param name="UserId">The assignee to remove.</param>
public sealed record RemoveTaskAssignee(string TaskKeyOrId, Guid UserId) : ICommand<TaskDetail>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
