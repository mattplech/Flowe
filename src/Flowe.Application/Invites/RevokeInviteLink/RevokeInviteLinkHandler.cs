// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Users;

namespace Flowe.Application.Invites.RevokeInviteLink;

/// <summary>
/// Any user with ManageInvites may revoke any unused link: a link is no user, so the rank rule of
/// requirements §6.7 doesn't apply to it.
/// </summary>
internal sealed class RevokeInviteLinkHandler(IInviteLinkRepository inviteLinks, IUnitOfWork unitOfWork)
    : ICommandHandler<RevokeInviteLink, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.System(SystemPermission.ManageInvites, OperationCategory.DestructiveAdministrative);

    public async Task<Result<Unit>> HandleAsync(RevokeInviteLink command, CancellationToken cancellationToken)
    {
        if (await inviteLinks.GetForRevokeAsync(command.InviteLinkId, cancellationToken) is not { } link)
        {
            return Errors.InviteLinkNotFound;
        }

        if (link.Revoke().Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        inviteLinks.Remove(link);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
