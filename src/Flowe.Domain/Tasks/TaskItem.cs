// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Domain.Common;
using Flowe.Domain.Ordering;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;

namespace Flowe.Domain.Tasks;

/// <summary>
/// A task (requirements §8.3). The C# type isn't called <c>Task</c>, which would clash with
/// <see cref="System.Threading.Tasks.Task"/>; everywhere else it is "task" (architecture: Domain
/// model). Its column and place change only by moving it; "Completed at" follows the done column
/// (requirements §8.2). Its lists are loaded only when a use case needs them, and a list that
/// wasn't loaded can't be changed (architecture: Hot paths and bulk changes). Checklist items and
/// attachments join it with their steps.
/// </summary>
public sealed class TaskItem : AggregateRoot
{
    public const int DescriptionMaxLength = 50_000;

    /// <summary>The most assignees a task can have (architecture: Limits).</summary>
    public const int MaxAssignees = 20;

    /// <summary>The most tags a task can have, those in the trash included (architecture: Limits).</summary>
    public const int MaxTags = 20;

    private readonly List<TaskAssignee> _assignees = [];
    private readonly List<TaskTag> _tags = [];
    private bool _assigneesLoaded;
    private bool _tagsLoaded;

    /// <summary>For EF Core, which sets the properties itself.</summary>
    private TaskItem()
    {
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    /// <summary>The number in the task key, counted per project and never reused (requirements §8.3).</summary>
    public long Number { get; private set; }

    public Guid ColumnId { get; private set; }

    /// <summary>The task's place in its column's manual order (ADR 0008).</summary>
    public OrderKey OrderKey { get; private set; } = null!;

    public TaskTitle Title { get; private set; } = null!;

    public MarkdownText Description { get; private set; } = MarkdownText.Empty;

    /// <summary>The plain-text preview the card shows, derived from the description whenever it changes.</summary>
    public string DescriptionPreview { get; private set; } = "";

    public TaskPriority Priority { get; private set; }

    public DateTimeOffset? DueAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    /// <summary>Set on every change to the task except reordering within its column (requirements §8.3).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Set while the task is in the done column (requirements §8.2).</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>
    /// When the task went to the trash on its own (requirements §8.8). A task deleted together with
    /// its column keeps none: the column's mark takes it off the board (ADR 0009).
    /// </summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>Who moved the task to the trash.</summary>
    public Guid? DeletedBy { get; private set; }

    /// <summary>Whether the task was moved to the trash on its own.</summary>
    public bool IsInTrash => DeletedAt is not null;

    /// <summary>Increases with every edit of the title, description, priority or due date, for conflict detection (ADR 0007).</summary>
    public int Version { get; private set; }

    /// <summary>Increases with every change, moves included, for ordering live updates (ADR 0007).</summary>
    public long Revision { get; private set; }

    public static DomainError NotAssignable { get; } =
        new("task.assignee_not_assignable", "Only members whose role lets them edit tasks can be assigned. Viewers can't be.");

    public static DomainError AssigneeLimitReached { get; } = new(
        "task.assignee_limit_reached",
        string.Create(CultureInfo.InvariantCulture, $"A task can have at most {MaxAssignees} assignees."));

    public static DomainError TagLimitReached { get; } = new(
        "task.tag_limit_reached",
        string.Create(CultureInfo.InvariantCulture, $"A task can have at most {MaxTags} tags."));

    /// <summary>The assigned members, in the order they were assigned; empty unless they were loaded.</summary>
    public IReadOnlyList<TaskAssignee> Assignees => _assignees;

    /// <summary>The task's tags, those in the trash included, in the order they were added; empty unless they were loaded.</summary>
    public IReadOnlyList<TaskTag> Tags => _tags;

    /// <summary>
    /// A new task at the given place in its column. Created in the done column, it is completed at
    /// once (requirements §8.2).
    /// </summary>
    public static TaskItem Create(
        Guid id,
        Guid projectId,
        TaskKey key,
        TaskColumn column,
        OrderKey orderKey,
        TaskFields fields,
        Guid creatorId,
        DateTimeOffset now)
    {
        var task = new TaskItem
        {
            Id = id,
            ProjectId = projectId,
            Number = key.Number,
            ColumnId = column.Id,
            OrderKey = orderKey,
            Title = fields.Title,
            Description = fields.Description,
            DescriptionPreview = Tasks.DescriptionPreview.From(fields.Description.Value),
            Priority = fields.Priority,
            DueAt = fields.DueAt,
            CreatedAt = now,
            CreatedBy = creatorId,
            UpdatedAt = now,
            CompletedAt = column.IsDone ? now : null,
            Version = 1,
            Revision = 1,
            _assigneesLoaded = true,
            _tagsLoaded = true,
        };
        task.Raise(new TaskCreated(projectId, id, key.Value, fields.Title.Value, column.Id, column.Name));
        return task;
    }

    /// <summary>
    /// Edits the title, description, priority and due date; each one given replaces the current
    /// value, and the rest stay as they are.
    /// </summary>
    /// <param name="key">The task's key, for the event that records the change.</param>
    /// <param name="changes">The new values.</param>
    /// <param name="expectedVersion">
    /// The version the edit was made on. When it is given and the task has changed since, the edit
    /// is refused with <see cref="Versions.Conflict"/> (requirements §9.1).
    /// </param>
    /// <param name="now">The time of the edit, which becomes "Updated at" if anything changes.</param>
    public DomainResult Update(TaskKey key, TaskFieldEdits changes, int? expectedVersion, DateTimeOffset now)
    {
        if (expectedVersion is { } expected && expected != Version)
        {
            return Versions.Conflict;
        }

        List<TaskFieldChange> changed = [];
        if (changes.Title is { } title && title.Value != Title.Value)
        {
            changed.Add(new TaskFieldChange("title", Title.Value, title.Value));
            Title = title;
        }

        if (changes.Description is { } description && description.Value != Description.Value)
        {
            changed.Add(new TaskFieldChange("description", null, null));
            Description = description;
            DescriptionPreview = Tasks.DescriptionPreview.From(description.Value);
        }

        if (changes.Priority is { } priority && priority != Priority)
        {
            changed.Add(new TaskFieldChange("priority", PriorityName(Priority), PriorityName(priority)));
            Priority = priority;
        }

        if (changes.DueAt is { } dueAt && dueAt.Value != DueAt)
        {
            changed.Add(new TaskFieldChange("dueAt", TimeText(DueAt), TimeText(dueAt.Value)));
            DueAt = dueAt.Value;
        }

        if (changed.Count == 0)
        {
            return DomainResult.Success;
        }

        Version++;
        Revision++;
        UpdatedAt = now;
        Raise(new TaskUpdated(ProjectId, Id, key.Value, Title.Value, changed));
        return DomainResult.Success;
    }

    /// <summary>
    /// Moves the task to a place in a column (requirements §8.4): <paramref name="to"/> may be the
    /// column it is in. A move to another column changes "Updated at", and "Completed at" when the
    /// task enters or leaves the done column (requirements §8.2, §8.3); reordering within the column
    /// changes neither. Moves never change the version, so they never conflict with edits (requirements §9.1).
    /// </summary>
    /// <param name="key">The task's key, for the event that records the move.</param>
    /// <param name="from">The column the task is in.</param>
    /// <param name="to">The column it moves to.</param>
    /// <param name="orderKey">Its new place in that column's manual order.</param>
    /// <param name="now">The time of the move.</param>
    public void MoveTo(TaskKey key, TaskColumn from, TaskColumn to, OrderKey orderKey, DateTimeOffset now)
    {
        if (from.Id != ColumnId)
        {
            throw new ArgumentException("The move starts in the task's column.", nameof(from));
        }

        if (to.Id != ColumnId)
        {
            ColumnId = to.Id;
            UpdatedAt = now;
            if (to.IsDone && !from.IsDone)
            {
                CompletedAt = now;
            }
            else if (!to.IsDone && from.IsDone)
            {
                CompletedAt = null;
            }
        }

        OrderKey = orderKey;
        Revision++;
        Raise(new TaskMoved(ProjectId, Id, key.Value, Title.Value, from.Id, from.Name, to.Id, to.Name));
    }

    /// <summary>
    /// Gives the task a new key in the same place of its column's order, when the column is
    /// rebalanced (architecture: Ordering algorithm). It isn't a change to the task, but its revision
    /// increases, so live updates of it stay in order.
    /// </summary>
    public void Rebalance(OrderKey orderKey)
    {
        if (orderKey == OrderKey)
        {
            return;
        }

        OrderKey = orderKey;
        Revision++;
    }

    /// <summary>The repository loaded the assignees with the task, so they can be changed.</summary>
    public void AssigneesWereLoaded() => _assigneesLoaded = true;

    /// <summary>
    /// Assigns a member of the task's project (requirements §8.3). Assigning someone already
    /// assigned changes nothing.
    /// </summary>
    /// <param name="key">The task's key, for the event that records the change.</param>
    /// <param name="userId">The member to assign.</param>
    /// <param name="role">The member's role in the project, or none when the user isn't a member.</param>
    /// <param name="now">The time of the change, which becomes "Updated at".</param>
    public DomainResult Assign(TaskKey key, Guid userId, ProjectRole? role, DateTimeOffset now)
    {
        EnsureAssigneesLoaded();
        if (role is null)
        {
            return Project.MemberNotFound;
        }

        if (_assignees.Exists(assignee => assignee.UserId == userId))
        {
            return DomainResult.Success;
        }

        if (!role.CanBeAssigned)
        {
            return NotAssignable;
        }

        if (_assignees.Count >= MaxAssignees)
        {
            return AssigneeLimitReached;
        }

        _assignees.Add(new TaskAssignee(Id, userId, now));
        UpdatedAt = now;
        Revision++;
        Raise(new TaskAssigneeAdded(ProjectId, Id, key.Value, Title.Value, userId));
        return DomainResult.Success;
    }

    /// <summary>Unassigns a member. Someone who isn't assigned, perhaps unassigned by someone else meanwhile, changes nothing.</summary>
    public void Unassign(TaskKey key, Guid userId, DateTimeOffset now)
    {
        EnsureAssigneesLoaded();
        if (_assignees.Find(assignee => assignee.UserId == userId) is not { } assignee)
        {
            return;
        }

        _assignees.Remove(assignee);
        UpdatedAt = now;
        Revision++;
        Raise(new TaskAssigneeRemoved(ProjectId, Id, key.Value, Title.Value, userId));
    }

    /// <summary>The repository loaded the tags with the task, those in the trash included, so they can be changed.</summary>
    public void TagsWereLoaded() => _tagsLoaded = true;

    /// <summary>
    /// Adds one of the project's tags (requirements §8.6). Adding a tag the task already has changes
    /// nothing. Tags in the trash count toward the limit, since they come back with their tag.
    /// </summary>
    /// <param name="key">The task's key, for the event that records the change.</param>
    /// <param name="tag">The tag, which the caller found among the project's tags outside the trash.</param>
    /// <param name="now">The time of the change, which becomes "Updated at".</param>
    public DomainResult AddTag(TaskKey key, Tag tag, DateTimeOffset now)
    {
        EnsureTagsLoaded();
        if (tag.ProjectId != ProjectId)
        {
            throw new ArgumentException("The tag belongs to the task's project.", nameof(tag));
        }

        if (_tags.Exists(row => row.TagId == tag.Id))
        {
            return DomainResult.Success;
        }

        if (_tags.Count >= MaxTags)
        {
            return TagLimitReached;
        }

        _tags.Add(new TaskTag(Id, tag.Id, now));
        UpdatedAt = now;
        Revision++;
        Raise(new TaskTagAdded(ProjectId, Id, key.Value, Title.Value, tag.Id, tag.Name.Value));
        return DomainResult.Success;
    }

    /// <summary>
    /// Removes a tag. A tag the task doesn't have, perhaps removed by someone else meanwhile,
    /// changes nothing (requirements §9.1).
    /// </summary>
    /// <param name="key">The task's key, for the event that records the change.</param>
    /// <param name="tagId">The tag to remove.</param>
    /// <param name="tagName">The tag's name, for the event.</param>
    /// <param name="now">The time of the change, which becomes "Updated at".</param>
    public void RemoveTag(TaskKey key, Guid tagId, string tagName, DateTimeOffset now)
    {
        EnsureTagsLoaded();
        if (_tags.Find(row => row.TagId == tagId) is not { } tag)
        {
            return;
        }

        _tags.Remove(tag);
        UpdatedAt = now;
        Revision++;
        Raise(new TaskTagRemoved(ProjectId, Id, key.Value, Title.Value, tagId, tagName));
    }

    /// <summary>
    /// Moves the task to the project's trash (requirements §8.8). It keeps its column and its place,
    /// which stay reserved for a restore. A task already in the trash stays as it was.
    /// </summary>
    /// <param name="key">The task's key, for the event that records the change.</param>
    /// <param name="userId">Who deletes it.</param>
    /// <param name="now">The time of the deletion, from which the trash counts its 30 days.</param>
    public void MoveToTrash(TaskKey key, Guid userId, DateTimeOffset now)
    {
        if (IsInTrash)
        {
            return;
        }

        DeletedAt = now;
        DeletedBy = userId;
        Revision++;
        Raise(new TaskDeleted(ProjectId, Id, key.Value, Title.Value));
    }

    /// <summary>
    /// Takes the task out of the trash (requirements §8.8): back to its own column at its own place,
    /// or into another column, which counts as a move from its own column to that one for
    /// "Completed at" (requirements §8.2). A task deleted together with its column, which has no mark
    /// of its own, is restored only by being moved to another column; one whose column is on the
    /// board and that isn't in the trash changes nothing.
    /// </summary>
    /// <param name="key">The task's key, for the event that records the change.</param>
    /// <param name="from">The column the task belongs to.</param>
    /// <param name="to">The column it returns to: <paramref name="from"/>, or another column on the board.</param>
    /// <param name="orderKey">Its place in <paramref name="to"/>; needed only when that is another column.</param>
    /// <param name="now">The time of the restore, which becomes "Updated at" when the column changes.</param>
    public void Restore(TaskKey key, TaskColumn from, TaskColumn to, OrderKey? orderKey, DateTimeOffset now)
    {
        if (from.Id != ColumnId)
        {
            throw new ArgumentException("The restore starts in the task's column.", nameof(from));
        }

        var moves = to.Id != ColumnId;
        if (!moves && !IsInTrash)
        {
            return;
        }

        if (moves)
        {
            ColumnId = to.Id;
            OrderKey = orderKey ?? throw new ArgumentNullException(nameof(orderKey), "A task restored to another column needs a place there.");
            UpdatedAt = now;
            if (to.IsDone && !from.IsDone)
            {
                CompletedAt = now;
            }
            else if (!to.IsDone && from.IsDone)
            {
                CompletedAt = null;
            }
        }

        DeletedAt = null;
        DeletedBy = null;
        Revision++;
        Raise(new TaskRestored(ProjectId, Id, key.Value, Title.Value, from.Id, from.Name, to.Id, to.Name));
    }

    /// <summary>Records that the task is deleted permanently from the trash; the repository removes its row (requirements §8.8).</summary>
    public void Purge(TaskKey key) => Raise(new TaskPurged(ProjectId, Id, key.Value, Title.Value));

    /// <summary>The level as the API names it, so the log reads like the API.</summary>
    private static string PriorityName(TaskPriority priority) => priority.ToString().ToLowerInvariant();

    private static string? TimeText(DateTimeOffset? time) =>
        time?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    /// <summary>Changing a list that wasn't loaded would lose its rows, so it is a programming error.</summary>
    private void EnsureAssigneesLoaded()
    {
        if (!_assigneesLoaded)
        {
            throw new InvalidOperationException("The task's assignees weren't loaded, so they can't be changed.");
        }
    }

    private void EnsureTagsLoaded()
    {
        if (!_tagsLoaded)
        {
            throw new InvalidOperationException("The task's tags weren't loaded, so they can't be changed.");
        }
    }
}

/// <summary>
/// The column a task is created in or moved between: whether it is the done column decides
/// "Completed at", and its name labels the move in the activity log.
/// </summary>
public sealed record TaskColumn(Guid Id, bool IsDone, string Name);

/// <summary>The fields a new task starts with; only the title is required (requirements §8.3).</summary>
public sealed record TaskFields(TaskTitle Title, MarkdownText Description, TaskPriority Priority, DateTimeOffset? DueAt);

/// <summary>An edit of a task's fields: a field that is none stays as it is.</summary>
/// <param name="Title">The new title.</param>
/// <param name="Description">The new description; empty clears it.</param>
/// <param name="Priority">The new priority.</param>
/// <param name="DueAt">The new due date, inside a box so that clearing it (a box holding none) differs from leaving it.</param>
public sealed record TaskFieldEdits(TaskTitle? Title, MarkdownText? Description, TaskPriority? Priority, DueDateEdit? DueAt);

/// <summary>A new due date, or none to clear it.</summary>
public sealed record DueDateEdit(DateTimeOffset? Value);
