// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Tasks;

/// <summary>
/// A member assigned to a task (requirements §8.3). Each assignment is a row of its own, so two
/// users assigning different people at once both succeed (requirements §9.1).
/// </summary>
public sealed class TaskAssignee
{
    /// <summary>For EF Core, which sets the properties itself.</summary>
    private TaskAssignee()
    {
    }

    internal TaskAssignee(Guid taskId, Guid userId, DateTimeOffset assignedAt)
    {
        TaskId = taskId;
        UserId = userId;
        AssignedAt = assignedAt;
    }

    public Guid TaskId { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>When the member was assigned; the task shows its assignees in this order.</summary>
    public DateTimeOffset AssignedAt { get; private set; }
}
