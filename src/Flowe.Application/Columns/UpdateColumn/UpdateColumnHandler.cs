// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Trash;
using Flowe.Domain.Columns;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;

namespace Flowe.Application.Columns.UpdateColumn;

internal sealed class UpdateColumnHandler(
    ProjectAccessContext projectAccess,
    IColumnRepository columns,
    IBoardReader boards,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateColumn, BoardColumn>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageColumns, OperationCategory.ProjectWork);

    public async Task<Result<BoardColumn>> HandleAsync(UpdateColumn command, CancellationToken cancellationToken)
    {
        var projectId = projectAccess.Access.ProjectId;
        var projectColumns = await columns.LoadForChangeAsync(projectId, command.ColumnId, cancellationToken);
        if (projectColumns?.Find(command.ColumnId) is not { } column)
        {
            return Errors.ColumnNotFound;
        }

        // The version is compared first: a stale edit is a conflict, whatever else is wrong with it.
        var changes = command.Changes;
        if (changes.Version is { } version && version != column.Version)
        {
            return Errors.Conflict(await ColumnResults.ReadAsync(boards, projectId, column.Id, cancellationToken));
        }

        var name = changes.Name is null ? null : ColumnName.Create(changes.Name);
        if (name is not null && projectColumns.CheckName(name, column.Id) is { } nameError)
        {
            // The column in the trash comes with the refusal, so the user can restore it instead.
            return projectColumns.FindInTrash(name) is { } trashed
                ? Errors.ColumnNameInTrash with { Current = new ItemInTrash(trashed.Id, trashed.Name.Value) }
                : Errors.FromDomain(nameError);
        }

        if (column.Update(name, changes.Color?.ToDomain(), changes.Version).Error is { } error)
        {
            return error == Versions.Conflict
                ? Errors.Conflict(await ColumnResults.ReadAsync(boards, projectId, column.Id, cancellationToken))
                : Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await ColumnResults.ReadAsync(boards, projectId, column.Id, cancellationToken);
    }
}
