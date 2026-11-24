// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Settings;

namespace Flowe.Application.Setup;

/// <summary>The installation's one settings row.</summary>
public interface ISystemSettingsRepository
{
    Task<bool> IsSetupCompletedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Takes the setup lock, then loads the settings. Two setups at the same moment run one after
    /// the other, so the second finds setup completed (architecture: Setup, registration and reset links).
    /// </summary>
    Task<SystemSettings> GetForSetupAsync(CancellationToken cancellationToken);
}
