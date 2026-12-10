// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Users;
using Flowe.Domain.Users;

namespace Flowe.Application.Profile.UpdatePreferences;

internal sealed class UpdatePreferencesHandler(
    IActorContext actorContext,
    IUserRepository users,
    IUserReader userReader,
    IUnitOfWork unitOfWork) : ICommandHandler<UpdatePreferences, CurrentUser>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.PersonalSettings);

    public async Task<Result<CurrentUser>> HandleAsync(UpdatePreferences command, CancellationToken cancellationToken)
    {
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Changing preferences needs a signed-in user.");
        var user = await users.FindAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("The signed-in user exists.");

        var current = user.Preferences;
        user.ChangePreferences(
            new UserPreferences(
                command.DateFormat?.ToDomain() ?? current.DateFormat,
                command.TimeFormat?.ToDomain() ?? current.TimeFormat,
                command.FirstDayOfWeek?.ToDomain() ?? current.FirstDayOfWeek),
            command.TimeZone is { } zone ? TimeZoneId.Create(zone) : user.TimeZone);
        await unitOfWork.CommitAsync(cancellationToken);
        return await userReader.CurrentUserAsync(userId, cancellationToken);
    }
}
