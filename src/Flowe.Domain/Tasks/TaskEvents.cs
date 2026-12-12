// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Tasks;

/// <summary>A task was created in a column (requirements §8.3, recorded per §10.1); the column's name is the one at the time.</summary>
public sealed record TaskCreated(Guid ProjectId, Guid TaskId, string Key, string Title, Guid ColumnId, string ColumnName) : IDomainEvent;

/// <summary>
/// A task's fields were edited; <paramref name="Changes"/> lists each changed field with its old and
/// new value. <paramref name="Title"/> is the title after the edit.
/// </summary>
public sealed record TaskUpdated(Guid ProjectId, Guid TaskId, string Key, string Title, IReadOnlyList<TaskFieldChange> Changes) : IDomainEvent;

/// <summary>
/// A task moved to another place in its column, or to another column (requirements §8.4, recorded
/// per §10.1); the title and the column names are those at the time.
/// </summary>
public sealed record TaskMoved(
    Guid ProjectId,
    Guid TaskId,
    string Key,
    string Title,
    Guid FromColumnId,
    string FromColumnName,
    Guid ToColumnId,
    string ToColumnName) : IDomainEvent;

/// <summary>A task was moved to the trash on its own (requirements §8.8).</summary>
public sealed record TaskDeleted(Guid ProjectId, Guid TaskId, string Key, string Title) : IDomainEvent;

/// <summary>
/// A task came back from the trash, to the column it belongs to or to another one (requirements
/// §8.8); the column names are those at the time.
/// </summary>
public sealed record TaskRestored(
    Guid ProjectId,
    Guid TaskId,
    string Key,
    string Title,
    Guid FromColumnId,
    string FromColumnName,
    Guid ToColumnId,
    string ToColumnName) : IDomainEvent;

/// <summary>A task was deleted permanently from the trash, by a user or by the 30-day purge (requirements §8.8).</summary>
public sealed record TaskPurged(Guid ProjectId, Guid TaskId, string Key, string Title) : IDomainEvent;

/// <summary>A member was assigned to a task (requirements §8.3).</summary>
public sealed record TaskAssigneeAdded(Guid ProjectId, Guid TaskId, string Key, string Title, Guid UserId) : IDomainEvent;

/// <summary>A member was unassigned from a task.</summary>
public sealed record TaskAssigneeRemoved(Guid ProjectId, Guid TaskId, string Key, string Title, Guid UserId) : IDomainEvent;

/// <summary>
/// A member lost all of a project's task assignments at once, because they left, were removed or
/// got a role that can't be assigned (requirements §7.4). One bulk event for every affected task,
/// whose keys are listed (architecture: Hot paths and bulk changes).
/// </summary>
public sealed record MemberUnassigned(Guid ProjectId, Guid UserId, IReadOnlyList<UnassignedTask> Tasks) : IDomainEvent;

/// <summary>A task a member was unassigned from in a bulk change, with its title at the time.</summary>
public sealed record UnassignedTask(Guid TaskId, string Key, string Title);

/// <summary>
/// One edited field of a task, with its values as text; a value that was or became empty is none.
/// The description is recorded without its values, which can be long.
/// </summary>
public sealed record TaskFieldChange(string Field, string? OldValue, string? NewValue);

/// <summary>A tag was added to a task (requirements §8.6); <paramref name="TagName"/> is its name at the time.</summary>
public sealed record TaskTagAdded(Guid ProjectId, Guid TaskId, string Key, string Title, Guid TagId, string TagName) : IDomainEvent;

/// <summary>A tag was removed from a task; <paramref name="TagName"/> is its name at the time.</summary>
public sealed record TaskTagRemoved(Guid ProjectId, Guid TaskId, string Key, string Title, Guid TagId, string TagName) : IDomainEvent;
