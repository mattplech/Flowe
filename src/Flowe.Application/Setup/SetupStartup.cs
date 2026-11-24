// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.Extensions.Logging;

namespace Flowe.Application.Setup;

/// <summary>
/// Step 6 of the startup sequence (architecture: Deployment and operations): while setup hasn't
/// been completed, enter setup mode and write the setup code to the log, where the operator reads it.
/// </summary>
public sealed partial class SetupStartup(
    ISystemSettingsRepository settings,
    SetupMode setupMode,
    ILogger<SetupStartup> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (await settings.IsSetupCompletedAsync(cancellationToken))
        {
            return;
        }

        LogSetupCode(logger, setupMode.Enter());
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "===== SETUP REQUIRED ===== Open Flowe in a browser and enter this setup code: {SetupCode} "
            + "===== A new code is generated at every start until setup is complete. =====")]
    private static partial void LogSetupCode(ILogger logger, string setupCode);
}
