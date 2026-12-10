// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Members.ListMembers;

internal sealed class ListMembersHandler(ProjectAccessContext projectAccess, IMemberReader members)
    : IQueryHandler<ListMembers, IReadOnlyList<MemberSummary>>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork);

    public async Task<Result<IReadOnlyList<MemberSummary>>> HandleAsync(ListMembers query, CancellationToken cancellationToken) =>
        Result.Success(await members.ListMembersAsync(projectAccess.Access.ProjectId, cancellationToken));
}
