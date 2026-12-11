// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;

namespace Flowe.Application.Projects.UpdateProjectTag;

internal sealed class UpdateProjectTagHandler(
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateProjectTag, ProjectTagSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageProject, OperationCategory.ProjectWork);

    public async Task<Result<ProjectTagSummary>> HandleAsync(UpdateProjectTag command, CancellationToken cancellationToken)
    {
        var project = await projects.GetForChangeAsync(projectAccess.Access.ProjectId, cancellationToken);
        var changes = command.Changes;
        var updated = project.UpdateTag(
            command.TagId,
            changes.Name is null ? null : TagName.Create(changes.Name),
            changes.Color?.ToDomain(),
            changes.Version);
        if (updated.Error is { } error)
        {
            return error == Versions.Conflict
                ? Errors.Conflict(ProjectTagResults.Of(project.FindTag(command.TagId)!))
                : Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return ProjectTagResults.Of(project.FindTag(command.TagId)!);
    }
}
