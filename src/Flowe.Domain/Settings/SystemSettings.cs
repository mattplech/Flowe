// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Users;

namespace Flowe.Domain.Settings;

/// <summary>
/// The installation's settings: exactly one row, which a migration creates (architecture:
/// Database roles). Registration mode, the global 2FA requirement and log retention join it
/// with the steps that need them.
/// </summary>
public sealed class SystemSettings : AggregateRoot
{
    public const int SingletonId = 1;

    public static DomainError SetupAlreadyCompleted { get; } =
        new("setup.already_completed", "Setup has already been completed. Sign in instead.");

    /// <summary>For EF Core, which loads the one row.</summary>
    private SystemSettings()
    {
    }

    public int Id { get; private set; } = SingletonId;

    public DateTimeOffset? SetupCompletedAt { get; private set; }

    public bool IsSetupCompleted => SetupCompletedAt is not null;

    /// <summary>Setup completes once; setup mode can never return (requirements §6.2).</summary>
    public DomainResult CompleteSetup(User superAdmin, DateTimeOffset now)
    {
        if (superAdmin.SystemRole != SystemRole.SuperAdmin)
        {
            throw new ArgumentException("Setup creates a Super Admin.", nameof(superAdmin));
        }

        if (IsSetupCompleted)
        {
            return SetupAlreadyCompleted;
        }

        SetupCompletedAt = now;
        Raise(new SetupCompleted(superAdmin.Id));
        return DomainResult.Success;
    }
}
