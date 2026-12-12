// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tasks.RemoveTaskTag;

/// <summary>
/// Removes a tag from a task (requirements §8.6). A tag the task doesn't have changes nothing. The
/// web app sends it only when the Undo popup has run out (ADR 0041).
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key, such as <c>WEB-42</c>, or internal ID.</param>
/// <param name="TagId">The tag to remove.</param>
public sealed record RemoveTaskTag(string TaskKeyOrId, Guid TagId) : ICommand<TaskDetail>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
