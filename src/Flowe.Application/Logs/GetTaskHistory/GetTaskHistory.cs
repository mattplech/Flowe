// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Logs.GetTaskHistory;

/// <summary>A page of a task's history, newest first, as the task detail dialog shows it (requirements §8.3, §10.1).</summary>
/// <param name="TaskKeyOrId">The task, by task key, such as <c>WEB-42</c>, or internal ID.</param>
/// <param name="Cursor">Where the page starts: the previous page's <c>nextCursor</c>.</param>
/// <param name="Limit">The most entries the page holds: 50 when left out, at most 200.</param>
public sealed record GetTaskHistory(string TaskKeyOrId, string? Cursor = null, int? Limit = null) : IQuery<TaskHistoryPage>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
