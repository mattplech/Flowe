// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Common.Contracts;
using Flowe.Domain.Columns;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class BoardReader(FloweDbContext db, UnitOfWork unitOfWork) : IBoardReader
{
    public async Task<Board> GetAsync(Guid projectId, Guid userId, CancellationToken cancellationToken)
    {
        var project = await (
            from row in db.Projects.AsNoTracking().Where(project => project.Id == projectId)
            join lastChange in db.ProjectLastChanges.AsNoTracking() on row.Id equals lastChange.ProjectId
            select new
            {
                row.Id,
                row.Key,
                row.Name,
                row.Description,
                row.Color,
                lastChange.ChangedAt,
                row.Version,
                Favorite = db.ProjectUserStates.Any(state => state.ProjectId == row.Id && state.UserId == userId && state.Favorite),
            }).SingleAsync(cancellationToken);
        var columns = await db.Columns.AsNoTracking().Where(column => column.ProjectId == projectId).ToListAsync(cancellationToken);
        var tasks = await TaskReader.ListSummariesAsync(db, projectId, project.Key, cancellationToken);
        var counts = tasks.CountBy(task => task.ColumnId).ToDictionary();
        var tags = await TagReader.ListSummariesAsync(db, projectId, cancellationToken);
        var members = await MemberReader.ListMembersAsync(db, projectId, cancellationToken);
        var sortModes = await (
            from preference in db.ColumnSortPreferences.AsNoTracking()
            join column in db.Columns.AsNoTracking() on preference.ColumnId equals column.Id
            where column.ProjectId == projectId && preference.UserId == userId
            select new { preference.ColumnId, preference.Mode }).ToListAsync(cancellationToken);

        return new Board(
            new BoardProject(
                project.Id,
                project.Key.Value,
                project.Name.Value,
                project.Description.Value,
                project.Color.ToContract(),
                tasks.Count,
                members.Count,
                project.ChangedAt,
                project.Version,
                project.Favorite),
            [.. columns.OrderBy(column => column.OrderKey).Select(column => ToBoardColumn(column, counts.GetValueOrDefault(column.Id)))],
            tasks,
            tags,
            members,
            [],
            sortModes.ToDictionary(sort => sort.ColumnId, sort => sort.Mode.ToContract()));
    }

    public async Task<BoardColumn?> FindColumnAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken)
    {
        // Inside a command, the column is read in the command's transaction, after its change.
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var column = await db.Columns.AsNoTracking()
            .SingleOrDefaultAsync(column => column.Id == columnId && column.ProjectId == projectId, cancellationToken);
        return column is null
            ? null
            : ToBoardColumn(column, await db.Tasks.CountAsync(task => task.ColumnId == columnId, cancellationToken));
    }

    private static BoardColumn ToBoardColumn(Column column, int taskCount) => new(
        column.Id,
        column.Name.Value,
        column.Color.ToContract(),
        column.IsDone,
        column.OrderKey.Value,
        taskCount,
        column.Version,
        column.Revision);
}
