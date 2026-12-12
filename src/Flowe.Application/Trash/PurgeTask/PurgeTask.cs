// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Trash.PurgeTask;

/// <summary>Deletes a task in the trash permanently (requirements §8.8). Available in the browser only (requirements §6.10).</summary>
/// <param name="TaskKeyOrId">The task, by task key or internal ID.</param>
public sealed record PurgeTask(string TaskKeyOrId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}
