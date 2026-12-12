// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Trash.GetTrash;

internal sealed class GetTrashHandler(ProjectAccessContext projectAccess, ITrashReader trash)
    : IQueryHandler<GetTrash, TrashContents>, IHasPolicy
{
    /// <summary>
    /// Every member may ask; what they see depends on DeleteTask, ManageColumns and ManageTags,
    /// which the handler applies (requirements §8.8). Loading the trash view counts like loading the board.
    /// </summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork).WithRateLimits(RateLimitClass.BoardLoads);

    public async Task<Result<TrashContents>> HandleAsync(GetTrash query, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        var visibility = TrashRules.VisibilityOf(access);
        return visibility.Any
            ? await trash.GetAsync(access.ProjectId, visibility, cancellationToken)
            : new TrashContents([], []);
    }
}
