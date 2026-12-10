// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Common.Security;
using Flowe.Application.Invites;
using Flowe.Application.Registration.CheckInviteLink;
using Flowe.Application.Users;
using Flowe.Domain.Users;

namespace Flowe.Application.Registration.Register;

/// <summary>
/// The invite link is used up in the same transaction that creates the account, under a lock on
/// the link, so it can be used once even by two registrations at the same moment (architecture:
/// Setup, registration and reset links).
/// </summary>
internal sealed class RegisterHandler(
    RegistrationSettings registration,
    IInviteLinkRepository inviteLinks,
    IUserRepository users,
    IAccountCredentials credentials,
    ISecretGenerator secrets,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<Register, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Anonymous();

    public async Task<Result<Unit>> HandleAsync(Register command, CancellationToken cancellationToken)
    {
        var token = command.InviteToken is { Length: > 0 and <= CheckInviteLinkHandler.MaxTokenLength } given ? given : null;
        if (token is null && registration.Mode == RegistrationMode.InviteOnly)
        {
            return Errors.RegistrationByInvitationOnly;
        }

        // Hashing takes a while, so it happens before the lock, which is then held for milliseconds.
        var passwordHash = await credentials.HashPasswordAsync(command.Password, cancellationToken);

        var now = timeProvider.GetUtcNow();
        var inviteLink = token is null ? null : await inviteLinks.GetForUseAsync(secrets.Hash(token), cancellationToken);
        if (inviteLink is not null && !inviteLink.IsUsableAt(now))
        {
            inviteLink = null;
        }

        // Missing, expired, used and revoked links get the same answer (requirements §6.3). While
        // registration is open, anyone may register, so an unusable link changes nothing.
        if (inviteLink is null && registration.Mode == RegistrationMode.InviteOnly)
        {
            return Errors.RegistrationByInvitationOnly;
        }

        // Old usernames still working as sign-in names count as taken (requirements §6.1). The
        // unique key of the username claims settles a race with another registration.
        if (await users.FindBySignInNameAsync(command.Username, cancellationToken) is not null)
        {
            return Errors.UsernameTaken;
        }

        var user = User.Register(
            Guid.CreateVersion7(now),
            Username.Create(command.Username),
            DisplayName.Create(command.DisplayName),
            TimeZoneId.Create(command.TimeZone),
            UserPreferences.WithRegional(command.DateFormat?.ToDomain(), command.TimeFormat?.ToDomain(), command.FirstDayOfWeek?.ToDomain()),
            inviteLink,
            now);
        users.Add(user);
        credentials.AddAccount(user.Id, passwordHash);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
