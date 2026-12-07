// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Projects.ListOwnProjects;

internal sealed class ListOwnProjectsHandler(IActorContext actorContext, IProjectReader projects)
    : IQueryHandler<ListOwnProjects, IReadOnlyList<ProjectSummary>>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.ProjectWork);

    public async Task<Result<IReadOnlyList<ProjectSummary>>> HandleAsync(ListOwnProjects query, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Listing one's projects needs a signed-in user.");
        return Result.Success(await projects.ListForMemberAsync(userId, cancellationToken));
    }
}
