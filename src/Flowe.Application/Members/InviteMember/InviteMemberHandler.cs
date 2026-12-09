// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Application.Users;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.InviteMember;

internal sealed class InviteMemberHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IUserRepository users,
    IProjectRepository projects,
    IMemberReader members,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<InviteMember, PendingInvitation>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageMembers, OperationCategory.Membership);

    public async Task<Result<PendingInvitation>> HandleAsync(InviteMember command, CancellationToken cancellationToken)
    {
        var actorId = Membership.UserIdOf(actorContext);
        var projectId = projectAccess.Access.ProjectId;

        // Only active users can be invited (requirements §7.4); the others look like no user at all.
        if (await users.FindAsync(command.Invitation.UserId, cancellationToken) is not { CanSignIn: true } invitee)
        {
            return Errors.UserNotFound;
        }

        var project = await projects.GetForMembershipChangeAsync(projectId, cancellationToken);
        if (Membership.ActingRole(project, actorId) is not { } actingRole)
        {
            return Errors.ProjectNotFound;
        }

        var now = timeProvider.GetUtcNow();
        var invitationId = Guid.CreateVersion7(now);
        var role = (command.Invitation.Role ?? RoleName.Viewer).ToDomain();
        if (project.Invite(invitationId, actingRole, actorId, invitee.Id, role, now).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await members.FindInvitationAsync(projectId, invitationId, cancellationToken)
            ?? throw new InvalidOperationException("An invitation that was just sent can be read.");
    }
}
