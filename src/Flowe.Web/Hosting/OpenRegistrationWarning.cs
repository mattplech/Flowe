// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Registration;

namespace Flowe.Web.Hosting;

/// <summary>
/// A startup check (architecture: Security, Startup checks): while registration is open, anyone
/// who can reach the server can create an account (requirements §6.3), so the app says so.
/// </summary>
internal sealed partial class OpenRegistrationWarning
{
    private OpenRegistrationWarning()
    {
    }

    public static void Run(IServiceProvider services)
    {
        if (services.GetRequiredService<RegistrationSettings>().Mode == RegistrationMode.Open)
        {
            LogOpenRegistration(services.GetRequiredService<ILogger<OpenRegistrationWarning>>());
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Registration is open (FLOWE_REGISTRATION=open): anyone who can reach this server can create an account. "
            + "Set FLOWE_REGISTRATION=invite-only to allow registration only through invite links.")]
    private static partial void LogOpenRegistration(ILogger logger);
}
