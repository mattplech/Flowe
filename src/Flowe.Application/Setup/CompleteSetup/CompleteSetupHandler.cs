// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Users;
using Flowe.Domain.Users;

namespace Flowe.Application.Setup.CompleteSetup;

internal sealed class CompleteSetupHandler(
    SetupMode setupMode,
    ISystemSettingsRepository settingsRepository,
    IUserRepository users,
    IAccountCredentials credentials,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CompleteSetup, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Anonymous().DuringSetup();

    public static FieldError WrongSetupCode { get; } = new(
        "wrong_setup_code",
        "This isn't the setup code. Copy the code from the app's log; each start creates a new one.");

    public async Task<Result<Unit>> HandleAsync(CompleteSetup command, CancellationToken cancellationToken)
    {
        if (!setupMode.IsActive)
        {
            return Errors.SetupAlreadyCompleted;
        }

        if (!setupMode.Accepts(command.SetupCode))
        {
            return Errors.Validation("setupCode", WrongSetupCode);
        }

        // Hashing takes a while, so it happens before the lock, which is then held for milliseconds.
        var passwordHash = await credentials.HashPasswordAsync(command.Password, cancellationToken);
        var settings = await settingsRepository.GetForSetupAsync(cancellationToken);

        var now = timeProvider.GetUtcNow();
        var superAdmin = User.CreateFirstSuperAdmin(
            Guid.CreateVersion7(now),
            Username.Create(command.Username),
            DisplayName.Create(command.DisplayName),
            TimeZoneId.Create(command.TimeZone),
            UserPreferences.WithRegional(command.DateFormat?.ToDomain(), command.TimeFormat?.ToDomain(), command.FirstDayOfWeek?.ToDomain()),
            now);
        if (settings.CompleteSetup(superAdmin, now).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        users.Add(superAdmin);
        credentials.AddAccount(superAdmin.Id, passwordHash);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
