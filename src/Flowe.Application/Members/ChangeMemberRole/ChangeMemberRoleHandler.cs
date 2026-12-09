// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Application.Tasks;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.ChangeMemberRole;

internal sealed class ChangeMemberRoleHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    ITaskRepository tasks,
    IMemberReader members,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<ChangeMemberRole, MemberSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageMembers, OperationCategory.Membership);

    public async Task<Result<MemberSummary>> HandleAsync(ChangeMemberRole command, CancellationToken cancellationToken)
    {
        var projectId = projectAccess.Access.ProjectId;
        var project = await projects.GetForMembershipChangeAsync(projectId, cancellationToken);
        if (Membership.ActingRole(project, Membership.UserIdOf(actorContext)) is not { } actingRole)
        {
            return Errors.ProjectNotFound;
        }

        var role = command.Change.Role.ToDomain();
        var changed = project.ChangeMemberRole(command.UserId, actingRole, role);
        if (changed.Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        // Members whose role can't be assigned lose their assignments, under the project's lock (requirements §7.4).
        if (changed.Value!.CanBeAssigned && !role.CanBeAssigned)
        {
            await Membership.UnassignEverywhereAsync(tasks, unitOfWork, project, command.UserId, timeProvider.GetUtcNow(), cancellationToken);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await members.FindMemberAsync(projectId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException("A member whose role was just changed can be read.");
    }
}
