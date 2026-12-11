// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Logs;

/// <summary>
/// One entry of a project's activity log or of a task's history (requirements §10.1), as the API
/// returns it. People are shown by their current names; everything else is as it was when it happened.
/// </summary>
/// <param name="Id">The entry's ID.</param>
/// <param name="OccurredAt">When it happened.</param>
/// <param name="Actor">Who did it, and through which channel.</param>
/// <param name="Action">What happened, as a stable code such as <c>task.moved</c>; new codes may be added.</param>
/// <param name="Target">What it happened to.</param>
/// <param name="Task">The task whose history the entry belongs to, if any.</param>
/// <param name="Changes">The changed fields with their old and new values.</param>
public sealed record ActivityEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    ActivityActor Actor,
    string Action,
    ActivityEntryTarget Target,
    ActivityEntryTask? Task,
    IReadOnlyList<ActivityChange> Changes);

/// <summary>Who made a change, shown as "John (via Claude)" (requirements §5.3).</summary>
/// <param name="User">The user; none only for the System actor.</param>
/// <param name="Channel">How the change reached Flowe.</param>
/// <param name="ClientName">The token's or connected app's name, for changes not made in the browser.</param>
public sealed record ActivityActor(Person? User, AccessChannel Channel, string? ClientName);

/// <summary>What an entry is about.</summary>
/// <param name="Type">A stable code: <c>project</c>, <c>column</c>, <c>task</c>, <c>tag</c>, <c>project_tag</c> or <c>member</c>; new codes may be added.</param>
/// <param name="Id">The target's ID.</param>
/// <param name="Label">Its name when it happened, such as a column's name; a task's key; a member's username.</param>
/// <param name="User">For members and invited users, the person, with their current name.</param>
public sealed record ActivityEntryTarget(string Type, Guid Id, string Label, Person? User);

/// <summary>The task an entry belongs to.</summary>
/// <param name="Id">The task's ID.</param>
/// <param name="Key">Its task key.</param>
/// <param name="Title">Its title when it happened; none for entries written before titles were recorded.</param>
/// <param name="Exists">Whether it can be opened: false once it has been deleted.</param>
public sealed record ActivityEntryTask(Guid Id, string Key, string? Title, bool Exists);

/// <summary>A changed field.</summary>
/// <param name="Field">The field, such as <c>title</c>, <c>column</c> or <c>assignees</c>.</param>
/// <param name="OldValue">The value before, as text; none when it was empty or wasn't recorded.</param>
/// <param name="NewValue">The value after, as text; none when it became empty or wasn't recorded.</param>
/// <param name="ValuesOmitted">True when the values are left out on purpose, as for descriptions (requirements §10.1).</param>
/// <param name="OldUser">For fields whose values are people, such as assignees: the person the old value names.</param>
/// <param name="NewUser">The person the new value names.</param>
public sealed record ActivityChange(
    string Field,
    string? OldValue,
    string? NewValue,
    bool ValuesOmitted,
    Person? OldUser,
    Person? NewUser);

/// <summary>A page of a project's activity log, newest first.</summary>
/// <param name="Items">The entries.</param>
/// <param name="NextCursor">Where the next, older page starts; none after the last page.</param>
public sealed record ActivityPage(IReadOnlyList<ActivityEntry> Items, string? NextCursor);

/// <summary>A page of a task's history, newest first.</summary>
/// <param name="Items">The entries.</param>
/// <param name="NextCursor">Where the next, older page starts; none after the last page.</param>
/// <param name="TotalCount">How many entries the history holds in all, which its heading shows (requirements §8.3).</param>
public sealed record TaskHistoryPage(IReadOnlyList<ActivityEntry> Items, string? NextCursor, int TotalCount);
