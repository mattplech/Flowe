// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Files;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class FileReader(FloweDbContext db) : IFileReader
{
    public Task<FileRecord?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Files.AsNoTracking()
            .Where(file => file.Id == id)
            .Select(file => new FileRecord(file.Id, file.Kind, file.ContentType, file.Size))
            .SingleOrDefaultAsync(cancellationToken);
}
