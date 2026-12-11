// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Tags;
using Flowe.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class TagReader(FloweDbContext db, UnitOfWork unitOfWork) : ITagReader
{
    public Task<IReadOnlyList<TagSummary>> ListAsync(Guid projectId, CancellationToken cancellationToken) =>
        ListSummariesAsync(db, projectId, cancellationToken);

    public async Task<TagSummary?> FindAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken)
    {
        // Inside a command, the tag is read in the command's transaction, after its change.
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var tag = await db.Tags.AsNoTracking()
            .SingleOrDefaultAsync(tag => tag.Id == tagId && tag.ProjectId == projectId, cancellationToken);
        return tag is null ? null : ToSummary(tag);
    }

    /// <summary>The project's tags outside the trash, in the order they were created.</summary>
    public static async Task<IReadOnlyList<TagSummary>> ListSummariesAsync(FloweDbContext db, Guid projectId, CancellationToken cancellationToken)
    {
        var tags = await db.Tags.AsNoTracking()
            .Where(tag => tag.ProjectId == projectId)
            .OrderBy(tag => tag.CreatedAt)
            .ThenBy(tag => tag.Id)
            .ToListAsync(cancellationToken);
        return [.. tags.Select(ToSummary)];
    }

    public static TagSummary ToSummary(Tag tag) => new(tag.Id, tag.Name.Value, tag.Color.ToContract(), tag.Version, tag.Revision);
}
