// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.ListProjectInvitations;

internal sealed class ListProjectInvitationsHandler(ProjectAccessContext projectAccess, IMemberReader members)
    : IQueryHandler<ListProjectInvitations, IReadOnlyList<PendingInvitation>>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ManageMembers, OperationCategory.ProjectWork);

    public async Task<Result<IReadOnlyList<PendingInvitation>>> HandleAsync(ListProjectInvitations query, CancellationToken cancellationToken) =>
        Result.Success(await members.ListInvitationsAsync(projectAccess.Access.ProjectId, cancellationToken));
}
