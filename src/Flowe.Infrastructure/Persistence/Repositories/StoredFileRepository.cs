// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Files;
using Flowe.Domain.Files;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class StoredFileRepository(FloweDbContext db, UnitOfWork unitOfWork) : IStoredFileRepository
{
    public void Add(StoredFile file) => db.Files.Add(file);

    public async Task<IReadOnlyList<StoredFile>> FindAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.Files.Where(file => ids.Contains(file.Id)).ToListAsync(cancellationToken);
    }

    public void Remove(StoredFile file) => db.Files.Remove(file);

    public async Task<IReadOnlySet<Guid>> FindRecordedAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return new HashSet<Guid>();
        }

        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return (await db.Files.Where(file => ids.Contains(file.Id)).Select(file => file.Id).ToListAsync(cancellationToken)).ToHashSet();
    }
}
