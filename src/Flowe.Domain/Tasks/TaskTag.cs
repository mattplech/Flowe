// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Tasks;

/// <summary>
/// A tag on a task (requirements §8.6). Each is a row of its own, so two users adding different
/// tags at once both succeed (requirements §9.1). A tag in the trash keeps its rows, which come
/// back with it (architecture: Soft delete, trash and archive).
/// </summary>
public sealed class TaskTag
{
    /// <summary>For EF Core, which sets the properties itself.</summary>
    private TaskTag()
    {
    }

    internal TaskTag(Guid taskId, Guid tagId, DateTimeOffset addedAt)
    {
        TaskId = taskId;
        TagId = tagId;
        AddedAt = addedAt;
    }

    public Guid TaskId { get; private set; }

    public Guid TagId { get; private set; }

    /// <summary>When the tag was added; the task shows its tags in this order.</summary>
    public DateTimeOffset AddedAt { get; private set; }
}
