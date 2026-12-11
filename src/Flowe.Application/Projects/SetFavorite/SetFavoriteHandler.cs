// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.SetFavorite;

internal sealed class SetFavoriteHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IProjectUserStates states,
    IUnitOfWork unitOfWork) : ICommandHandler<SetFavorite, Unit>, IHasPolicy
{
    /// <summary>A personal setting about a project every member can see (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.PersonalSettings);

    public async Task<Result<Unit>> HandleAsync(SetFavorite command, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Starring a project needs a signed-in user.");

        // Only members have favorites; whoever else can view a project has nothing to star.
        if (!await states.SetFavoriteAsync(projectAccess.Access.ProjectId, userId, command.Favorite, cancellationToken))
        {
            return Errors.ProjectNotFound;
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
