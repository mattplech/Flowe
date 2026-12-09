// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Members.ListOwnInvitations;

internal sealed class ListOwnInvitationsHandler(IActorContext actorContext, IMemberReader members)
    : IQueryHandler<ListOwnInvitations, IReadOnlyList<OwnInvitation>>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.ProjectWork);

    public async Task<Result<IReadOnlyList<OwnInvitation>>> HandleAsync(ListOwnInvitations query, CancellationToken cancellationToken) =>
        Result.Success(await members.ListOwnInvitationsAsync(Membership.UserIdOf(actorContext), cancellationToken));
}
