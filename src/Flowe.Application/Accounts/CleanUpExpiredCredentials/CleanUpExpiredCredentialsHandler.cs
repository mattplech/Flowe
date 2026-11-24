// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Accounts.CleanUpExpiredCredentials;

internal sealed class CleanUpExpiredCredentialsHandler(
    ISessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CleanUpExpiredCredentials, CredentialCleanup>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Internal();

    public async Task<Result<CredentialCleanup>> HandleAsync(
        CleanUpExpiredCredentials command,
        CancellationToken cancellationToken)
    {
        var expiredSessions = await sessions.DeleteExpiredAsync(timeProvider.GetUtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return new CredentialCleanup(expiredSessions);
    }
}
