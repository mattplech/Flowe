// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Common.Security;
using Flowe.Application.Invites;

namespace Flowe.Application.Registration.CheckInviteLink;

internal sealed class CheckInviteLinkHandler(IInviteReader invites, ISecretGenerator secrets, TimeProvider timeProvider)
    : IQueryHandler<CheckInviteLink, InviteLinkCheck>, IHasPolicy
{
    /// <summary>Far longer than any token Flowe issues; anything longer isn't worth hashing.</summary>
    internal const int MaxTokenLength = 128;

    public static OperationPolicy Policy { get; } = OperationPolicy.Anonymous();

    public async Task<Result<InviteLinkCheck>> HandleAsync(CheckInviteLink query, CancellationToken cancellationToken) =>
        new InviteLinkCheck(
            query.Token is { Length: > 0 and <= MaxTokenLength } token
            && await invites.IsUsableAsync(secrets.Hash(token), timeProvider.GetUtcNow(), cancellationToken));
}
