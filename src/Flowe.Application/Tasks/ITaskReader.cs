// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Tasks;

/// <summary>The read side of tasks: projections straight into DTOs, without change tracking (architecture: Persistence).</summary>
public interface ITaskReader
{
    /// <summary>A task of the project with all its fields, or none when the project has no such task.</summary>
    Task<TaskDetail?> FindAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken);
}
