// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Tasks;

internal static class TaskResults
{
    /// <summary>A task as the detail dialog shows it, read after the change, inside the same request.</summary>
    public static async Task<TaskDetail> ReadAsync(ITaskReader tasks, Guid projectId, Guid taskId, CancellationToken cancellationToken) =>
        await tasks.FindAsync(projectId, TaskLocator.Parse(taskId.ToString()), cancellationToken)
            ?? throw new InvalidOperationException("A task that was just changed can be read.");

    /// <summary>A task as the board shows it, read after the change, inside the same request.</summary>
    public static async Task<TaskSummary> ReadSummaryAsync(ITaskReader tasks, Guid projectId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await ReadAsync(tasks, projectId, taskId, cancellationToken);
        return new TaskSummary(
            task.Id,
            task.Key,
            task.ColumnId,
            task.OrderKey,
            task.Title,
            task.DescriptionPreview,
            task.Priority,
            task.DueAt,
            task.CreatedAt,
            task.UpdatedAt,
            task.CompletedAt,
            [.. task.Assignees.Select(assignee => assignee.Id)],
            [.. task.Tags.Select(tag => tag.Id)],
            task.Revision);
    }
}
