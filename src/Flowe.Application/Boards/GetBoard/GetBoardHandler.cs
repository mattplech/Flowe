// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Boards.GetBoard;

internal sealed class GetBoardHandler(ProjectAccessContext projectAccess, IBoardReader boards)
    : IQueryHandler<GetBoard, Board>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork).WithRateLimits(RateLimitClass.BoardLoads);

    public async Task<Result<Board>> HandleAsync(GetBoard query, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        var board = await boards.GetAsync(access.ProjectId, cancellationToken);
        return board with { Permissions = [.. access.Permissions.Order().Select(permission => permission.ToContract())] };
    }
}
