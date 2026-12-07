// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Columns.MoveColumn;

internal sealed class MoveColumnHandler(
    ProjectAccessContext projectAccess,
    IColumnRepository columns,
    IBoardReader boards,
    IUnitOfWork unitOfWork) : ICommandHandler<MoveColumn, BoardColumn>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageColumns, OperationCategory.ProjectWork);

    public async Task<Result<BoardColumn>> HandleAsync(MoveColumn command, CancellationToken cancellationToken)
    {
        var projectId = projectAccess.Access.ProjectId;
        var projectColumns = await columns.LoadForChangeAsync(projectId, command.ColumnId, cancellationToken);
        if (projectColumns?.Find(command.ColumnId) is not { } column)
        {
            return Errors.ColumnNotFound;
        }

        // Neighbours that aren't columns of this project are treated as gone (architecture: Authorization).
        if (projectColumns.Move(column, command.After, command.Before).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await ColumnResults.ReadAsync(boards, projectId, column.Id, cancellationToken);
    }
}
