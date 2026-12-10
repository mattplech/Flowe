// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.SearchInvitees;

internal sealed class SearchInviteesHandler(ProjectAccessContext projectAccess, IMemberReader members)
    : IQueryHandler<SearchInvitees, IReadOnlyList<Invitee>>, IHasPolicy
{
    /// <summary>Searches are rate-limited, so the search can't be used to list every user quickly (architecture: Rate limiting).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageMembers, OperationCategory.Membership).WithRateLimits(RateLimitClass.Searches);

    public async Task<Result<IReadOnlyList<Invitee>>> HandleAsync(SearchInvitees query, CancellationToken cancellationToken) =>
        Result.Success(await members.SearchInviteesAsync(
            projectAccess.Access.ProjectId,
            query.Text.Trim(),
            SearchInvitees.MaxResults,
            cancellationToken));
}
