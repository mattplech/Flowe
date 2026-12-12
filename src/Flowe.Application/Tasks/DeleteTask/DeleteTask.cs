// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Tasks.DeleteTask;

/// <summary>
/// Moves a task to the project's trash, from which it can be restored for 30 days (requirements §8.8).
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key or internal ID.</param>
public sealed record DeleteTask(string TaskKeyOrId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
