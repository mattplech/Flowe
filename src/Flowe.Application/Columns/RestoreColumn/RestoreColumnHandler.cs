// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Columns.RestoreColumn;

internal sealed class RestoreColumnHandler(
    ProjectAccessContext projectAccess,
    IColumnRepository columns,
    IBoardReader boards,
    IUnitOfWork unitOfWork) : ICommandHandler<RestoreColumn, BoardColumn>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageColumns, OperationCategory.ProjectWork);

    public async Task<Result<BoardColumn>> HandleAsync(RestoreColumn command, CancellationToken cancellationToken)
    {
        // Under the project's lock, like every change to the board's columns (architecture: Concurrency).
        var projectId = projectAccess.Access.ProjectId;
        var projectColumns = await columns.LoadForChangeAsync(projectId, command.ColumnId, cancellationToken);
        if (projectColumns?.FindInTrash(command.ColumnId) is { } column)
        {
            projectColumns.Restore(column);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        else if (projectColumns?.Find(command.ColumnId) is null)
        {
            return Errors.ColumnNotFound;
        }

        return await ColumnResults.ReadAsync(boards, projectId, command.ColumnId, cancellationToken);
    }
}
