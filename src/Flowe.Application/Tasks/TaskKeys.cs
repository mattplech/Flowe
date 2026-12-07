// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks;

internal static class TaskKeys
{
    /// <summary>A task's key, from the authorized project's key and the task's number.</summary>
    public static TaskKey Of(ProjectAccess access, TaskItem task) => TaskKey.Of(ProjectKey.Create(access.ProjectKey), task.Number);
}
