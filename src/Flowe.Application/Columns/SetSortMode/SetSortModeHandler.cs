// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Columns.SetSortMode;

internal sealed class SetSortModeHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IColumnSortModes sortModes,
    IUnitOfWork unitOfWork) : ICommandHandler<SetSortMode, Unit>, IHasPolicy
{
    /// <summary>Personal sort modes are personal settings (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.PersonalSettings);

    public async Task<Result<Unit>> HandleAsync(SetSortMode command, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Sorting a column needs a signed-in user.");
        if (!await sortModes.SetAsync(projectAccess.Access.ProjectId, command.ColumnId, userId, command.Mode.ToDomain(), cancellationToken))
        {
            return Errors.ColumnNotFound;
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
