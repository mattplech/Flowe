// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.UpdateProject;

internal sealed class UpdateProjectHandler(
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    IProjectReader projectReader,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateProject, ProjectDetails>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageProject, OperationCategory.ProjectWork);

    public async Task<Result<ProjectDetails>> HandleAsync(UpdateProject command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        var project = await projects.GetForChangeAsync(access.ProjectId, cancellationToken);
        var changes = command.Changes;
        var updated = project.Update(
            changes.Name is null ? null : ProjectName.Create(changes.Name),
            changes.Description is null ? null : MarkdownText.Create(changes.Description, Project.DescriptionMaxLength),
            changes.Color?.ToDomain(),
            changes.Version);
        if (updated.Error is { } error)
        {
            return error == Versions.Conflict
                ? Errors.Conflict(await ProjectResults.ReadAsync(projectReader, access, cancellationToken))
                : Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await ProjectResults.ReadAsync(projectReader, access, cancellationToken);
    }
}
