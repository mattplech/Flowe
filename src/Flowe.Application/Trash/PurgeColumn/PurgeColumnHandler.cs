// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Columns;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Trash.PurgeColumn;

internal sealed class PurgeColumnHandler(
    ProjectAccessContext projectAccess,
    IColumnRepository columns,
    IUnitOfWork unitOfWork) : ICommandHandler<PurgeColumn, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.PurgeTrash, OperationCategory.DestructiveAdministrative);

    public async Task<Result<Unit>> HandleAsync(PurgeColumn command, CancellationToken cancellationToken)
    {
        // Columns in the trash are seen only with ManageColumns (requirements §8.8).
        var access = projectAccess.Access;
        if (!access.Has(ProjectPermission.ManageColumns)
            || await columns.GetForPurgeAsync(access.ProjectId, command.ColumnId, cancellationToken) is not { } column)
        {
            return Errors.ColumnNotFound;
        }

        column.Purge();
        columns.Remove(column);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
