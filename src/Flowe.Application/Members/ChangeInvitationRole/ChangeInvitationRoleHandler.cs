// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.ChangeInvitationRole;

internal sealed class ChangeInvitationRoleHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    IMemberReader members,
    IUnitOfWork unitOfWork) : ICommandHandler<ChangeInvitationRole, PendingInvitation>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageMembers, OperationCategory.Membership);

    public async Task<Result<PendingInvitation>> HandleAsync(ChangeInvitationRole command, CancellationToken cancellationToken)
    {
        var projectId = projectAccess.Access.ProjectId;
        var project = await projects.GetForMembershipChangeAsync(projectId, cancellationToken);
        if (Membership.ActingRole(project, Membership.UserIdOf(actorContext)) is not { } actingRole)
        {
            return Errors.ProjectNotFound;
        }

        if (project.ChangeInvitationRole(command.InvitationId, actingRole, command.Change.Role.ToDomain()).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await members.FindInvitationAsync(projectId, command.InvitationId, cancellationToken)
            ?? throw new InvalidOperationException("An invitation that was just changed can be read.");
    }
}
