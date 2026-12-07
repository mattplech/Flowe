// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Columns.DeleteColumn;

internal sealed class DeleteColumnHandler(
    ProjectAccessContext projectAccess,
    IColumnRepository columns,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteColumn, Unit>, IHasPolicy
{
    /// <summary>Destructive until the trash makes deleting reversible (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageColumns, OperationCategory.DestructiveAdministrative);

    public async Task<Result<Unit>> HandleAsync(DeleteColumn command, CancellationToken cancellationToken)
    {
        if (await columns.GetForDeleteAsync(projectAccess.Access.ProjectId, command.ColumnId, cancellationToken) is not { } column)
        {
            return Errors.ColumnNotFound;
        }

        if (column.Delete().Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        columns.Remove(column);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
