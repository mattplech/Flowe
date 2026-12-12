// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Columns;
using Flowe.Domain.Columns;
using Flowe.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class ColumnRepository(FloweDbContext db, UnitOfWork unitOfWork) : IColumnRepository
{
    public async Task<ProjectColumns?> LoadForChangeAsync(Guid projectId, Guid? lockedColumnId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        await db.Projects.Where(project => project.Id == projectId)
            .ForNoKeyUpdate(LockLevel.Project)
            .Select(project => project.Id)
            .ToListAsync(cancellationToken);

        if (lockedColumnId is { } columnId && !await LockAsync(projectId, columnId, cancellationToken))
        {
            return null;
        }

        // Names, places and the limit include the trash (architecture: Soft delete, trash and archive).
        var columns = await db.Columns.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(column => column.ProjectId == projectId)
            .ToListAsync(cancellationToken);
        return new ProjectColumns(projectId, columns);
    }

    public async Task<Column?> GetForDeleteAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await LockAsync(projectId, columnId, cancellationToken) && await db.Columns.SingleOrDefaultAsync(column => column.Id == columnId, cancellationToken) is { } column
            ? column
            : null;
    }

    public async Task<Column?> GetForPurgeAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var columns = await db.Columns.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(column => column.Id == columnId && column.ProjectId == projectId && column.DeletedAt != null)
            .ForNoKeyUpdate(LockLevel.Column)
            .ToListAsync(cancellationToken);
        return columns.Count == 1 ? columns[0] : null;
    }

    public void Add(Column column) => db.Columns.Add(column);

    public void Remove(Column column) => db.Columns.Remove(column);

    /// <summary>
    /// Locks the column, on the board or in the trash, looked up within the project only
    /// (architecture: Authorization). The caller decides which of the two it needs.
    /// </summary>
    private async Task<bool> LockAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken)
    {
        var locked = await db.Columns.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(column => column.Id == columnId && column.ProjectId == projectId)
            .ForNoKeyUpdate(LockLevel.Column)
            .Select(column => column.Id)
            .ToListAsync(cancellationToken);
        return locked.Count == 1;
    }
}
