// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.GetProject;

internal sealed class GetProjectHandler(ProjectAccessContext projectAccess, IProjectReader projects)
    : IQueryHandler<GetProject, ProjectDetails>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork);

    public async Task<Result<ProjectDetails>> HandleAsync(GetProject query, CancellationToken cancellationToken) =>
        await ProjectResults.ReadAsync(projects, projectAccess.Access, cancellationToken);
}
