// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Tasks.DeleteTask;

/// <summary>
/// Deletes a task. Until the trash exists, deleting is permanent and available in the browser only
/// (requirements §8.11).
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key or internal ID.</param>
public sealed record DeleteTask(string TaskKeyOrId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
