// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Tags;

namespace Flowe.Application.Tags;

/// <summary>Tags for commands. Every lookup stays within the authorized project (architecture: Authorization).</summary>
public interface ITagRepository
{
    /// <summary>
    /// Locks the project's row, then the tag's row if one is given, and loads all of the project's
    /// tags, those in the trash included. Tag names and the tag limit concern the whole project,
    /// and the tag's lock keeps it from being deleted or restored meanwhile (architecture: Concurrency).
    /// </summary>
    /// <returns>The tags, or none when the given tag isn't one of the project's, in the trash or not.</returns>
    Task<TagCatalog?> LoadForChangeAsync(Guid projectId, Guid? lockedTagId, CancellationToken cancellationToken);

    /// <summary>Locks and loads one tag of the project, outside the trash, for moving it to the trash.</summary>
    Task<Tag?> GetForDeleteAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks and loads one tag of the project in the trash, for deleting it permanently; its places
    /// on tasks go with it.
    /// </summary>
    Task<Tag?> GetForPurgeAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks tags of the project for share, in ID order, so they can't be deleted until the
    /// transaction ends while other tasks get them too, and loads them (architecture: Concurrency).
    /// Tags in the trash and tags of other projects are left out.
    /// </summary>
    Task<IReadOnlyList<Tag>> LockForTasksAsync(Guid projectId, IReadOnlyCollection<Guid> tagIds, CancellationToken cancellationToken);

    /// <summary>The name of a tag of the project, those in the trash included, without locking it; none when there is no such tag.</summary>
    Task<string?> FindNameAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken);

    void Add(Tag tag);

    void Remove(Tag tag);
}
