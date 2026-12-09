// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.RevokeInvitation;

internal sealed class RevokeInvitationHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    IUnitOfWork unitOfWork) : ICommandHandler<RevokeInvitation, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageMembers, OperationCategory.Membership);

    public async Task<Result<Unit>> HandleAsync(RevokeInvitation command, CancellationToken cancellationToken)
    {
        var project = await projects.GetForMembershipChangeAsync(projectAccess.Access.ProjectId, cancellationToken);
        if (Membership.ActingRole(project, Membership.UserIdOf(actorContext)) is not { } actingRole)
        {
            return Errors.ProjectNotFound;
        }

        if (project.RevokeInvitation(command.InvitationId, actingRole).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
