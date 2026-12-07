// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.CheckProjectKey;

internal sealed class CheckProjectKeyHandler(IProjectRepository projects, ProjectKeys projectKeys)
    : IQueryHandler<CheckProjectKey, ProjectKeyCheck>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.ProjectWork)
        .WithRateLimits(RateLimitClass.ProjectKeyChecksPerMinute, RateLimitClass.ProjectKeyChecksPerDay);

    public async Task<Result<ProjectKeyCheck>> HandleAsync(CheckProjectKey query, CancellationToken cancellationToken)
    {
        if (query.Key is { } typed)
        {
            var key = ProjectKey.Create(typed);
            var taken = await projects.FindTakenKeysAsync([key.Value], cancellationToken);
            return new ProjectKeyCheck(key.Value, taken.Count == 0);
        }

        var generated = await projectKeys.FirstFreeAsync(query.Name, cancellationToken);
        return new ProjectKeyCheck(generated.Value, Available: true);
    }
}
