// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks;

/// <summary>
/// A task as a request names it: by its internal ID or its task key, such as <c>WEB-42</c>. A value
/// that parses as a UUID is an ID, anything else a key (architecture: Identifiers). Lookups take
/// place within the authorized project only, so a task of another project isn't found.
/// </summary>
public sealed record TaskLocator
{
    private TaskLocator(Guid? id, TaskKey? key)
    {
        Id = id;
        Key = key;
    }

    public Guid? Id { get; }

    /// <summary>The task key, when the request named one that is valid.</summary>
    public TaskKey? Key { get; }

    /// <summary>Whether the value named no task at all, being neither a UUID nor a task key.</summary>
    public bool IsNothing => Id is null && Key is null;

    public static TaskLocator Parse(string taskKeyOrId) =>
        Guid.TryParse(taskKeyOrId, out var id) ? new TaskLocator(id, null) : new TaskLocator(null, TaskKey.TryParse(taskKeyOrId));
}
