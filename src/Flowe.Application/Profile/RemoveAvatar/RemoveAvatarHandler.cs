// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Files;
using Flowe.Application.Users;

namespace Flowe.Application.Profile.RemoveAvatar;

internal sealed class RemoveAvatarHandler(
    IActorContext actorContext,
    IUserRepository users,
    IUserReader userReader,
    IStoredFileRepository files,
    IUnitOfWork unitOfWork) : ICommandHandler<RemoveAvatar, CurrentUser>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.PersonalSettings);

    public async Task<Result<CurrentUser>> HandleAsync(RemoveAvatar command, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Removing an avatar needs a signed-in user.");

        // Locked like an upload, which would otherwise keep the files removed here.
        await users.LockAsync(userId, cancellationToken);
        var user = await users.FindAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("The signed-in user exists.");
        foreach (var removed in await files.FindAsync(user.RemoveAvatar(), cancellationToken))
        {
            removed.Delete();
            files.Remove(removed);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await userReader.CurrentUserAsync(userId, cancellationToken);
    }
}
