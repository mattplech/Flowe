// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Boards.GetBoard;

internal sealed class GetBoardHandler(IActorContext actorContext, ProjectAccessContext projectAccess, IBoardReader boards)
    : IQueryHandler<GetBoard, Board>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork).WithRateLimits(RateLimitClass.BoardLoads);

    public async Task<Result<Board>> HandleAsync(GetBoard query, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Opening a board needs a signed-in user.");
        var access = projectAccess.Access;
        var board = await boards.GetAsync(access.ProjectId, userId, cancellationToken);
        return board with { Permissions = [.. access.Permissions.Order().Select(permission => permission.ToContract())] };
    }
}
