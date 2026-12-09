// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Invites;

namespace Flowe.Application.Accounts.CleanUpExpiredCredentials;

internal sealed class CleanUpExpiredCredentialsHandler(
    ISessionRepository sessions,
    IInviteLinkRepository inviteLinks,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CleanUpExpiredCredentials, CredentialCleanup>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Internal();

    public async Task<Result<CredentialCleanup>> HandleAsync(
        CleanUpExpiredCredentials command,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var expiredSessions = await sessions.DeleteExpiredAsync(now, cancellationToken);

        // Used links stay: the admin area shows who used them (requirements §6.3).
        var expiredInviteLinks = await inviteLinks.DeleteExpiredUnusedAsync(now, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return new CredentialCleanup(expiredSessions, expiredInviteLinks);
    }
}
