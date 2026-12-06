// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Tasks;

namespace Flowe.Application.Common.Requests;

/// <summary>
/// A project as a request names it: by its internal ID or by its project key, or through one of
/// its tasks, by the task's ID or task key. A value that parses as a UUID is an ID, anything else
/// a key; the two can't be confused (architecture: Identifiers, Resolving project access).
/// </summary>
public sealed record ProjectLocator
{
    private ProjectLocator(Guid? id, string? key, Guid? taskId)
    {
        Id = id;
        Key = key;
        TaskId = taskId;
    }

    public Guid? Id { get; }

    /// <summary>The key as given, converted to uppercase like every project key (requirements §7.1).</summary>
    public string? Key { get; }

    /// <summary>The internal ID of a task of the project, for requests that name a task by ID.</summary>
    public Guid? TaskId { get; }

    public static ProjectLocator Parse(string value) =>
        Guid.TryParse(value, out var id) ? new ProjectLocator(id, null, null) : new ProjectLocator(null, value.Trim().ToUpperInvariant(), null);

    /// <summary>
    /// The project of the task a request names by ID or task key. The project key of a task key
    /// names the project; a value that is neither names no project.
    /// </summary>
    public static ProjectLocator ForTask(string taskKeyOrId) =>
        Guid.TryParse(taskKeyOrId, out var taskId) ? new ProjectLocator(null, null, taskId)
            : TaskKey.TryParse(taskKeyOrId) is { } key ? new ProjectLocator(null, key.Project.Value, null)
            : new ProjectLocator(null, "", null);

    public override string ToString() => Id?.ToString() ?? TaskId?.ToString() ?? Key!;
}
