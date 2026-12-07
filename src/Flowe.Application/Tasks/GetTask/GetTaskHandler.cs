// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tasks.GetTask;

internal sealed class GetTaskHandler(ProjectAccessContext projectAccess, ITaskReader tasks)
    : IQueryHandler<GetTask, TaskDetail>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork);

    public async Task<Result<TaskDetail>> HandleAsync(GetTask query, CancellationToken cancellationToken) =>
        await tasks.FindAsync(projectAccess.Access.ProjectId, TaskLocator.Parse(query.TaskKeyOrId), cancellationToken) is { } task
            ? task
            : Errors.TaskNotFound;
}
