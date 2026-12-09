// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Users;
using Flowe.Domain.Users;

namespace Flowe.Application.Profile.UpdateProfile;

internal sealed class UpdateProfileHandler(
    IActorContext actorContext,
    IUserRepository users,
    IUserReader userReader,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdateProfile, CurrentUser>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.PersonalSettings);

    public async Task<Result<CurrentUser>> HandleAsync(UpdateProfile command, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Changing the profile needs a signed-in user.");
        var user = await users.FindAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("The signed-in user exists.");

        user.ChangeDisplayName(DisplayName.Create(command.DisplayName));
        await unitOfWork.CommitAsync(cancellationToken);
        return await userReader.CurrentUserAsync(userId, cancellationToken);
    }
}
