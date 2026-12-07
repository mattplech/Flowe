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

        var columns = await db.Columns.Where(column => column.ProjectId == projectId).ToListAsync(cancellationToken);
        return new ProjectColumns(projectId, columns);
    }

    public async Task<Column?> GetForDeleteAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await LockAsync(projectId, columnId, cancellationToken)
            ? await db.Columns.SingleAsync(column => column.Id == columnId, cancellationToken)
            : null;
    }

    public void Add(Column column) => db.Columns.Add(column);

    public void Remove(Column column) => db.Columns.Remove(column);

    /// <summary>Locks the column, looked up within the project only (architecture: Authorization).</summary>
    private async Task<bool> LockAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken)
    {
        var locked = await db.Columns.Where(column => column.Id == columnId && column.ProjectId == projectId)
            .ForNoKeyUpdate(LockLevel.Column)
            .Select(column => column.Id)
            .ToListAsync(cancellationToken);
        return locked.Count == 1;
    }
}
