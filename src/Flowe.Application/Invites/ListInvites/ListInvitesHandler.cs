// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Logs;
using Flowe.Domain.Users;

namespace Flowe.Application.Invites.ListInvites;

internal sealed class ListInvitesHandler(IInviteReader invites, TimeProvider timeProvider)
    : IQueryHandler<ListInvites, InviteList>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.System(SystemPermission.ManageInvites, OperationCategory.ReadOnlyAdministration)
            .AuditedAs(AuditActions.InvitesListed);

    public async Task<Result<InviteList>> HandleAsync(ListInvites query, CancellationToken cancellationToken) =>
        await invites.ListAsync(timeProvider.GetUtcNow(), cancellationToken);
}
