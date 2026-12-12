// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Tags;
using Flowe.Domain.Tags;
using Flowe.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class TagRepository(FloweDbContext db, UnitOfWork unitOfWork) : ITagRepository
{
    public async Task<TagCatalog?> LoadForChangeAsync(Guid projectId, Guid? lockedTagId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        await db.Projects.Where(project => project.Id == projectId)
            .ForNoKeyUpdate(LockLevel.Project)
            .Select(project => project.Id)
            .ToListAsync(cancellationToken);

        if (lockedTagId is { } tagId && !await LockAsync(projectId, tagId, cancellationToken))
        {
            return null;
        }

        // Names in the trash stay taken, and tags there count toward the limit (architecture: Limits).
        var tags = await db.Tags.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(tag => tag.ProjectId == projectId)
            .ToListAsync(cancellationToken);
        return new TagCatalog(projectId, tags);
    }

    public async Task<Tag?> GetForDeleteAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await LockAsync(projectId, tagId, cancellationToken) && await db.Tags.SingleOrDefaultAsync(tag => tag.Id == tagId, cancellationToken) is { } tag
            ? tag
            : null;
    }

    public async Task<Tag?> GetForPurgeAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var tags = await db.Tags.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(tag => tag.Id == tagId && tag.ProjectId == projectId && tag.DeletedAt != null)
            .ForNoKeyUpdate(LockLevel.Tag)
            .ToListAsync(cancellationToken);
        return tags.Count == 1 ? tags[0] : null;
    }

    public async Task<IReadOnlyList<Tag>> LockForTasksAsync(Guid projectId, IReadOnlyCollection<Guid> tagIds, CancellationToken cancellationToken)
    {
        if (tagIds.Count == 0)
        {
            return [];
        }

        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.Tags.Where(tag => tag.ProjectId == projectId && tagIds.Contains(tag.Id))
            .OrderBy(tag => tag.Id)
            .ForShare(LockLevel.Tag)
            .ToListAsync(cancellationToken);
    }

    public async Task<string?> FindNameAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken)
    {
        var names = await db.Tags.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(tag => tag.Id == tagId && tag.ProjectId == projectId)
            .Select(tag => tag.Name)
            .ToListAsync(cancellationToken);
        return names.Count == 1 ? names[0].Value : null;
    }

    public void Add(Tag tag) => db.Tags.Add(tag);

    public void Remove(Tag tag) => db.Tags.Remove(tag);

    /// <summary>
    /// Locks the tag, in the trash or not, looked up within the project only (architecture:
    /// Authorization). The caller decides which of the two it needs.
    /// </summary>
    private async Task<bool> LockAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken)
    {
        var locked = await db.Tags.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(tag => tag.Id == tagId && tag.ProjectId == projectId)
            .ForNoKeyUpdate(LockLevel.Tag)
            .Select(tag => tag.Id)
            .ToListAsync(cancellationToken);
        return locked.Count == 1;
    }
}
