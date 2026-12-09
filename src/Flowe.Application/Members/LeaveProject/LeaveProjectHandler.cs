// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Application.Tasks;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.LeaveProject;

internal sealed class LeaveProjectHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    ITaskRepository tasks,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<LeaveProject, Unit>, IHasPolicy
{
    /// <summary>Every member may leave, so the permission is the one every member has.</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.Membership);

    public async Task<Result<Unit>> HandleAsync(LeaveProject command, CancellationToken cancellationToken)
    {
        var userId = Membership.UserIdOf(actorContext);
        var project = await projects.GetForMembershipChangeAsync(projectAccess.Access.ProjectId, cancellationToken);
        if (project.Leave(userId).Error is { } error)
        {
            return error == Project.MemberNotFound ? Errors.ProjectNotFound : Errors.FromDomain(error);
        }

        await Membership.UnassignEverywhereAsync(tasks, unitOfWork, project, userId, timeProvider.GetUtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
