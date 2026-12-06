// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Tasks;

/// <summary>The task limit from the server configuration (requirements §14.5, architecture: Limits).</summary>
/// <param name="MaxTasksPerProject">How many tasks a project may hold, trash included, archived tasks not.</param>
public sealed record TaskLimits(int MaxTasksPerProject)
{
    public bool AllowsAnotherTask(int tasks) => tasks < MaxTasksPerProject;
}
