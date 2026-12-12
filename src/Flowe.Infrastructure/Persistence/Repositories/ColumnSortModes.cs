// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Columns;
using Flowe.Domain.Columns;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

/// <summary>
/// One statement per change, so two tabs sorting the same column at once can't collide. A column
/// in the trash, or of another project, is not found.
/// </summary>
internal sealed class ColumnSortModes(FloweDbContext db, UnitOfWork unitOfWork) : IColumnSortModes
{
    public async Task<bool> SetAsync(Guid projectId, Guid columnId, Guid userId, TaskSortMode mode, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        if (!await db.Columns.AnyAsync(column => column.Id == columnId && column.ProjectId == projectId, cancellationToken))
        {
            return false;
        }

        if (mode == TaskSortMode.Manual)
        {
            // The manual order is the default, so it is stored as no row.
            await db.Database.ExecuteSqlAsync(
                $"DELETE FROM column_sort_modes WHERE column_id = {columnId} AND user_id = {userId}",
                cancellationToken);
            return true;
        }

        // Stored as its snake_case name, like the converter of the mapping.
        var code = JsonNamingPolicy.SnakeCaseLower.ConvertName(mode.ToString());
        return await PersonalRowWrites.ChangedAnyRowAsync(() => db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO column_sort_modes (column_id, user_id, mode) VALUES ({columnId}, {userId}, {code})
            ON CONFLICT (column_id, user_id) DO UPDATE SET mode = excluded.mode
            """,
            cancellationToken));
    }
}
