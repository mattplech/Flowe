// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Common.Security;
using Flowe.Application.Users;
using Flowe.Domain.Sessions;

namespace Flowe.Application.Accounts.SignIn;

/// <summary>
/// The password step of sign-in. 2FA, and the growing delays after wrong passwords, arrive with
/// step 8 of the delivery plan; until then the HTTP layer limits sign-ins per IP address.
/// </summary>
internal sealed class SignInHandler(
    IUserRepository users,
    ISessionRepository sessions,
    IAccountCredentials credentials,
    ISecretGenerator secrets,
    IDeviceDescriber devices,
    IRequestContext requestContext,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SignIn, SignedIn>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Anonymous();

    public async Task<Result<SignedIn>> HandleAsync(SignIn command, CancellationToken cancellationToken)
    {
        var user = await users.FindBySignInNameAsync(command.Username, cancellationToken);
        var passwordMatches = await credentials.VerifyPasswordAsync(user?.Id, command.Password, cancellationToken);

        // One answer for an unknown name, a wrong password and a deactivated account, so the
        // error reveals nothing. The audit entry records the attempt either way.
        if (user is null || !passwordMatches || !user.CanSignIn)
        {
            unitOfWork.Record(new SignInFailed(user?.Id, command.Username.Trim()));
            await unitOfWork.CommitAsync(cancellationToken);
            return Errors.SignInFailed;
        }

        var now = timeProvider.GetUtcNow();
        var token = secrets.CreateToken();
        var session = Session.Start(
            Guid.CreateVersion7(now),
            user,
            secrets.Hash(token),
            secrets.CreateToken(),
            requestContext.IpAddress,
            devices.Describe(requestContext.UserAgent),
            now);
        sessions.Add(session);
        await unitOfWork.CommitAsync(cancellationToken);

        return new SignedIn(token, session.ExpiresAt);
    }
}
