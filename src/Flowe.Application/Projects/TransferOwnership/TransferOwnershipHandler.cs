// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Users;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.TransferOwnership;

internal sealed class TransferOwnershipHandler(
    ProjectAccessContext projectAccess,
    IUserRepository users,
    IProjectRepository projects,
    ProjectLimits limits,
    IUnitOfWork unitOfWork) : ICommandHandler<TransferOwnership, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageProject, OperationCategory.DestructiveAdministrative)
            .WithReauthentication();

    public async Task<Result<Unit>> HandleAsync(TransferOwnership command, CancellationToken cancellationToken)
    {
        var newOwnerId = command.Transfer.UserId;

        // The new Owner's user row first, then the project (architecture: Concurrency), so two
        // transfers to the same user can't both pass the project limit.
        await users.LockAsync(newOwnerId, cancellationToken);
        var project = await projects.GetForChangeAsync(projectAccess.Access.ProjectId, cancellationToken);
        if (project.FindMember(newOwnerId) is null)
        {
            return Errors.MemberNotFound;
        }

        if (project.Owner.UserId != newOwnerId
            && !limits.AllowsAnotherProject(await projects.CountOwnedAsync(newOwnerId, cancellationToken)))
        {
            return Errors.ProjectLimitReached with
            {
                Message = string.Create(
                    CultureInfo.InvariantCulture,
                    $"This member already owns {limits.MaxOwnedProjectsPerUser} projects, the most allowed."),
            };
        }

        if (project.TransferOwnership(newOwnerId).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
