// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;

namespace Flowe.Application.Projects.CreateProjectTag;

internal sealed class CreateProjectTagHandler(
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateProjectTag, ProjectTagSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageProject, OperationCategory.ProjectWork);

    public async Task<Result<ProjectTagSummary>> HandleAsync(CreateProjectTag command, CancellationToken cancellationToken)
    {
        var project = await projects.GetForChangeAsync(projectAccess.Access.ProjectId, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var tagId = Guid.CreateVersion7(now);
        if (project.AddTag(tagId, TagName.Create(command.Tag.Name), command.Tag.Color.ToDomain(), now).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return ProjectTagResults.Of(project.FindTag(tagId)!);
    }
}
