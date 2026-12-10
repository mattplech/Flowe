// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Common.Security;
using Flowe.Application.Users;
using Flowe.Domain.Invites;
using Flowe.Domain.Users;

namespace Flowe.Application.Invites.CreateInviteLink;

internal sealed class CreateInviteLinkHandler(
    IActorContext actorContext,
    IUserRepository users,
    IInviteLinkRepository inviteLinks,
    ISecretGenerator secrets,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateInviteLink, CreatedInviteLink>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.System(SystemPermission.ManageInvites, OperationCategory.DestructiveAdministrative)
            .WithReauthentication()
            .WithRateLimits(RateLimitClass.CredentialCreations);

    public async Task<Result<CreatedInviteLink>> HandleAsync(CreateInviteLink command, CancellationToken cancellationToken)
    {
        var creatorId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Creating an invite link needs the signed-in user.");
        var creator = await users.FindAsync(creatorId, cancellationToken)
            ?? throw new InvalidOperationException("The signed-in user doesn't exist.");

        var now = timeProvider.GetUtcNow();
        var token = secrets.CreateToken();
        var link = InviteLink.Create(
            Guid.CreateVersion7(now),
            creator,
            secrets.Hash(token),
            InviteLinkExpiry.Create(command.ExpiresInDays),
            now);
        inviteLinks.Add(link);
        await unitOfWork.CommitAsync(cancellationToken);

        return new CreatedInviteLink(link.Id, token, link.ExpiresAt);
    }
}
