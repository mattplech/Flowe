// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Columns.DeleteColumn;

internal sealed class DeleteColumnHandler(
    ProjectAccessContext projectAccess,
    IActorContext actorContext,
    IColumnRepository columns,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DeleteColumn, Unit>, IHasPolicy
{
    /// <summary>Project work: the trash keeps what is deleted restorable (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageColumns, OperationCategory.ProjectWork);

    public async Task<Result<Unit>> HandleAsync(DeleteColumn command, CancellationToken cancellationToken)
    {
        if (await columns.GetForDeleteAsync(projectAccess.Access.ProjectId, command.ColumnId, cancellationToken) is not { } column)
        {
            return Errors.ColumnNotFound;
        }

        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Deleting a column needs a signed-in user.");
        if (column.MoveToTrash(userId, timeProvider.GetUtcNow()).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
