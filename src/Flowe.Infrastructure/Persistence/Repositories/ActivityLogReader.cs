// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Logs;
using Flowe.Application.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

/// <summary>
/// Pages of activity entries, newest first, continued with a cursor on <c>(occurred_at, id)</c>,
/// which the indexes on project and task serve in order (architecture: Database).
/// </summary>
internal sealed class ActivityLogReader(FloweDbContext db) : IActivityLogReader
{
    private static readonly JsonSerializerOptions ChangeFormat = new(JsonSerializerDefaults.Web);

    public async Task<ActivityPage> ListAsync(
        Guid projectId,
        ActivityFilter filter,
        ActivityCursor? after,
        int limit,
        CancellationToken cancellationToken)
    {
        var entries = db.ActivityLog.AsNoTracking().Where(entry => entry.ProjectId == projectId);
        if (filter.UserId is { } userId)
        {
            entries = entries.Where(entry => entry.ActorUserId == userId);
        }

        if (filter.Actions is { } actions)
        {
            entries = entries.Where(entry => actions.Contains(entry.Action));
        }

        if (filter.From is { } from)
        {
            entries = entries.Where(entry => entry.OccurredAt >= from);
        }

        if (filter.Before is { } before)
        {
            entries = entries.Where(entry => entry.OccurredAt < before);
        }

        var (items, nextCursor) = await PageAsync(entries, after, limit, cancellationToken);
        return new ActivityPage(items, nextCursor);
    }

    public async Task<Guid?> FindTaskIdAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken)
    {
        var tasks = db.Tasks.AsNoTracking().Where(row => row.ProjectId == projectId);
        tasks = task.Id is { } id ? tasks.Where(row => row.Id == id)
            : task.Key is { } key ? tasks.Where(row => row.Number == key.Number)
            : tasks.Where(_ => false);
        return await tasks.Select(row => (Guid?)row.Id).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<TaskHistoryPage> ListTaskHistoryAsync(
        Guid projectId,
        Guid taskId,
        ActivityCursor? after,
        int limit,
        CancellationToken cancellationToken)
    {
        var entries = db.ActivityLog.AsNoTracking().Where(entry => entry.ProjectId == projectId && entry.TaskId == taskId);
        var totalCount = await entries.CountAsync(cancellationToken);
        var (items, nextCursor) = await PageAsync(entries, after, limit, cancellationToken);
        return new TaskHistoryPage(items, nextCursor, totalCount);
    }

    private async Task<(IReadOnlyList<ActivityEntry> Items, string? NextCursor)> PageAsync(
        IQueryable<ActivityLogEntry> entries,
        ActivityCursor? after,
        int limit,
        CancellationToken cancellationToken)
    {
        if (after is { } cursor)
        {
            // A row comparison, so the index continues exactly where the previous page ended.
            entries = entries.Where(entry => EF.Functions.LessThan(
                ValueTuple.Create(entry.OccurredAt, entry.Id),
                ValueTuple.Create(cursor.OccurredAt, cursor.Id)));
        }

        var rows = await entries
            .OrderByDescending(entry => entry.OccurredAt)
            .ThenByDescending(entry => entry.Id)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);
        var page = rows.Count > limit ? rows[..limit] : rows;
        var nextCursor = rows.Count > limit ? ActivityCursor.After(page[^1]).ToString() : null;

        var changes = page.ToDictionary(entry => entry.Id, entry => ChangesOf(entry.Changes));
        var people = await PeopleAsync(
            [
                .. page.Select(entry => entry.ActorUserId).OfType<Guid>(),
                .. page.Where(entry => entry.TargetType == ActivityTargetTypes.Member).Select(entry => entry.TargetId),
                .. changes.Values.SelectMany(list => list).SelectMany(change => new[] { change.OldUserId, change.NewUserId }).OfType<Guid>(),
            ],
            cancellationToken);

        // Tasks in the trash can't be opened either: the query filter leaves them out.
        var taskIds = page.Select(entry => entry.TaskId).OfType<Guid>().Distinct().ToList();
        var existingTasks = taskIds.Count == 0
            ? []
            : (await db.Tasks.AsNoTracking().Where(row => taskIds.Contains(row.Id)).Select(row => row.Id).ToListAsync(cancellationToken)).ToHashSet();

        return ([.. page.Select(entry => ToEntry(entry, changes[entry.Id], people, existingTasks))], nextCursor);
    }

    private static ActivityEntry ToEntry(
        ActivityLogEntry entry,
        List<StoredChange> changes,
        Dictionary<Guid, Person> people,
        HashSet<Guid> existingTasks) =>
        new(
            entry.Id,
            entry.OccurredAt,
            new ActivityActor(PersonOrNone(entry.ActorUserId, people), entry.ActorChannel, entry.ActorClientName),
            entry.Action,
            new ActivityEntryTarget(
                entry.TargetType,
                entry.TargetId,
                entry.TargetLabel,
                entry.TargetType == ActivityTargetTypes.Member ? PersonOrNone(entry.TargetId, people) : null),
            entry.TaskId is { } taskId
                ? new ActivityEntryTask(
                    taskId,
                    entry.TargetType == ActivityTargetTypes.Task ? entry.TargetLabel : "",
                    entry.TaskTitle,
                    existingTasks.Contains(taskId))
                : null,
            [
                .. changes.Select(change => new ActivityChange(
                    change.Field,
                    change.OldValue,
                    change.NewValue,
                    change.ValuesOmitted,
                    PersonOrNone(change.OldUserId, people),
                    PersonOrNone(change.NewUserId, people))),
            ]);

    private static Person? PersonOrNone(Guid? userId, Dictionary<Guid, Person> people) =>
        userId is { } id && people.TryGetValue(id, out var person) ? person : null;

    private static List<StoredChange> ChangesOf(string? json) =>
        json is null ? [] : JsonSerializer.Deserialize<List<StoredChange>>(json, ChangeFormat) ?? [];

    private async Task<Dictionary<Guid, Person>> PeopleAsync(IReadOnlyList<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var users = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).ToListAsync(cancellationToken);
        return users.ToDictionary(
            user => user.Id,
            user => MemberReader.PersonOf(user.Id, user.Username, user.DisplayName, user.AvatarFileId, user.AvatarThumbnailFileId));
    }

    /// <summary>A changed field as <see cref="ActivityRecorder"/> stores it.</summary>
    private sealed record StoredChange(
        string Field,
        string? OldValue,
        string? NewValue,
        bool ValuesOmitted,
        Guid? OldUserId,
        Guid? NewUserId);
}
