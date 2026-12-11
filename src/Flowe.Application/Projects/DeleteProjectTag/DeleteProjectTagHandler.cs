// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.DeleteProjectTag;

internal sealed class DeleteProjectTagHandler(
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteProjectTag, Unit>, IHasPolicy
{
    /// <summary>Permanent by design, like removing a tag from a task, so it is ordinary project work (requirements §7.1).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageProject, OperationCategory.ProjectWork);

    public async Task<Result<Unit>> HandleAsync(DeleteProjectTag command, CancellationToken cancellationToken)
    {
        var project = await projects.GetForChangeAsync(projectAccess.Access.ProjectId, cancellationToken);
        project.DeleteTag(command.TagId);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
