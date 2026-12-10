// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.DeleteProject;

internal sealed class DeleteProjectHandler(
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DeleteProject, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageProject, OperationCategory.DestructiveAdministrative)
            .WithReauthentication();

    public async Task<Result<Unit>> HandleAsync(DeleteProject command, CancellationToken cancellationToken)
    {
        // The project's row lock waits for membership changes and assignments under way.
        var project = await projects.GetForChangeAsync(projectAccess.Access.ProjectId, cancellationToken);
        project.Delete();
        await projects.DeleteAsync(project, timeProvider.GetUtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
