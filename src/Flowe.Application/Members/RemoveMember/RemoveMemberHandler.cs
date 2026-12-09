// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Application.Tasks;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.RemoveMember;

internal sealed class RemoveMemberHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    ITaskRepository tasks,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RemoveMember, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageMembers, OperationCategory.Membership);

    public async Task<Result<Unit>> HandleAsync(RemoveMember command, CancellationToken cancellationToken)
    {
        var project = await projects.GetForMembershipChangeAsync(projectAccess.Access.ProjectId, cancellationToken);
        if (Membership.ActingRole(project, Membership.UserIdOf(actorContext)) is not { } actingRole)
        {
            return Errors.ProjectNotFound;
        }

        if (project.RemoveMember(command.UserId, actingRole).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await Membership.UnassignEverywhereAsync(tasks, unitOfWork, project, command.UserId, timeProvider.GetUtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
